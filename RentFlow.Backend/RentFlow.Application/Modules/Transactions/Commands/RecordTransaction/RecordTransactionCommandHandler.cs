using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Contracts.Documents;
using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Domain.Entities;
using RentFlow.Domain.Entities.Finance;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Transactions.Commands.RecordTransaction;

public sealed class RecordTransactionCommandHandler(
    IAppDbContext ctx, 
    IAppCurrentUser currentUser, 
    TimeProvider time,
    ICurrencyConverter converter)
    : IRequestHandler<RecordTransactionCommand, RecordTransactionCommandDto>
{
    public async Task<RecordTransactionCommandDto> Handle(RecordTransactionCommand cmd, CancellationToken ct)
    {
        var userId = currentUser.UserId
                ?? throw new UnauthorizedAccessException("An authenticated user is required.");
        var key = string.IsNullOrWhiteSpace(cmd.IdempotencyKey) ? null : cmd.IdempotencyKey.Trim();

        if (key is not null && await FindExistingAsync(userId, key, ct) is { } existing) return existing;

        var contract = await ctx.Contracts
            .Include(c => c.Request)
            .FirstOrDefaultAsync(c => c.Id == cmd.ContractId && !c.IsDeleted, ct);

        var isPayer = contract is not null && contract.BuyerOrTenantId == userId;
        var isReceiver = contract is not null && !isPayer && (contract.SellerOrLandlordId == userId || currentUser.IsAdmin);
        if (contract is null || (!isPayer && !isReceiver)) throw Problems.NotFound("Ugovor nije pronađen.");

        var now = time.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(now);

        var status = cmd.Status ?? (isReceiver ? TransactionStatus.Completed : TransactionStatus.Pending);
        if (status == TransactionStatus.Failed)
            throw Problems.Invalid("status", "Uplata se ne može evidentirati kao neuspjela. Odbijte uplatu na čekanju.");
        if (!isReceiver && status != TransactionStatus.Pending)
            throw Problems.Invalid("status", "Samo primalac može evidentirati potvrđenu uplatu. Uplatu možete prijaviti kao „Na čekanju“.");

        var denied = TransactionRules.CanRecord(cmd.Purpose, contract.ContractType, contract.Status);
        if (denied is not null) throw Problems.Invalid("purpose", denied);

        var problems = new List<(string Field, string Message)>();
        problems.AddRange(TransactionRules.ValidateAmount(cmd.Amount));
        problems.AddRange(TransactionRules.ValidatePaymentDate(
            cmd.PaymentDate, DateOnly.FromDateTime(contract.Request.CreatedAtUtc), today));
        if (TransactionRules.ValidateNote(cmd.Purpose, cmd.Note) is { } noteError) problems.Add(("Note", noteError));
        if (problems.Count > 0)
            throw new ValidationException(problems.Select(p => new ValidationFailure(p.Field, p.Message)));

        RentInstallmentEntity? installment = null;
        if (cmd.Purpose == TransactionPurpose.Rent)
        {
            if (cmd.InstallmentId is null) throw Problems.Invalid("installmentId", "Odaberite ratu najamnine.");

            installment = await ctx.RentInstallments.FirstOrDefaultAsync(
                    i => i.Id == cmd.InstallmentId && i.ContractId == contract.Id && !i.IsDeleted, ct)
                ?? throw Problems.Invalid("installmentId", "Rata ne postoji za ovaj ugovor.");

            if (installment.Status != InstallmentStatus.Unpaid)
                throw Problems.Invalid("installmentId",
                    installment.Status == InstallmentStatus.Paid ? "Rata je već plaćena." : "Rata je otkazana.");
        }
        else if (cmd.InstallmentId is not null)
        {
            throw Problems.Invalid("installmentId", "Rata se može odabrati samo za najamninu.");
        }

        var quote = await converter.ConvertAsync(
            cmd.Amount, contract.CurrencyId, cmd.PaidCurrencyId ?? contract.CurrencyId, cmd.PaymentDate, ct);

        if (!PaymentReview.Matches(cmd.ExpectedPaidAmount, null, quote.ToAmount, quote.ToCurrencyId))
            throw Problems.Conflict(
                $"Preračun se promijenio: uplata sada iznosi {ContractTexts.Money(quote.ToAmount, quote.ToCode)}. " +
                "Pregledajte novi iznos i potvrdite ponovo.");

        if (cmd.Purpose == TransactionPurpose.Deposit && (contract.Deposit ?? 0m) <= 0m)
            throw Problems.Invalid("purpose", "Ugovor nema dogovoren depozit.");

        decimal? limit = cmd.Purpose switch
        {
            TransactionPurpose.Rent => installment!.Amount,
            TransactionPurpose.Deposit => contract.Deposit,
            TransactionPurpose.Sale => contract.Amount,
            _ => null
        };

        if (limit is { } max)
        {
            var installmentId = installment?.Id;
            var purpose = cmd.Purpose;
            var live = ctx.Transactions.Where(t => !t.IsDeleted && t.ContractId == contract.Id && t.Status != TransactionStatus.Failed);

            var used = await (purpose == TransactionPurpose.Rent
                    ? live.Where(t => t.InstallmentId == installmentId)
                    : live.Where(t => t.Purpose == purpose))
                .SumAsync(t => t.OriginalAmount, ct);

            var refunds = ctx.Refunds.Where(r => !r.IsDeleted && r.Status == RefundStatus.Completed && r.Transaction.ContractId == contract.Id);
            var refunded = await (purpose == TransactionPurpose.Rent
                    ? refunds.Where(r => r.Transaction.InstallmentId == installmentId)
                    : refunds.Where(r => r.Transaction.Purpose == purpose))
                .SumAsync(r => r.ContractAmount, ct);
            used = Math.Max(0m, used - refunded);

            var remaining = PaymentMath.Remaining(max, used);
            if (cmd.Amount > remaining)
                throw Problems.Invalid("amount", remaining <= 0
                    ? "Za ovu stavku je već evidentiran puni iznos."
                    : $"Iznos je veći od preostalog dijela ({ContractTexts.Money(remaining, quote.FromCode)}).");
        }

        var snapshot = ConversionSnapshot.From(quote, cmd.PaymentDate);
        var integrity = ConversionVerifier.Check(snapshot);
        if (integrity.Count > 0)
            throw new InvalidOperationException("The conversion did not pass its own integrity check: " + string.Join(" ", integrity));

        var transaction = new TransactionEntity
        {
            ContractId = contract.Id,
            InstallmentId = installment?.Id,
            PayerId = contract.BuyerOrTenantId,       
            RecordedById = userId,
            Purpose = cmd.Purpose,
            Method = cmd.Method,
            PaymentDate = cmd.PaymentDate,
            OriginalAmount = quote.FromAmount,
            OriginalCurrencyId = quote.FromCurrencyId,
            PaidAmount = quote.ToAmount,
            PaidCurrencyId = quote.ToCurrencyId,
            ExchangeRateId = quote.ExchangeRateId,     
            AppliedRate = quote.Rate,
            Status = status,
            Note = cmd.Note.TrimToNull(),
            IdempotencyKey = key,
            BaseCurrencyCode = quote.BaseCode,
            OriginalRateToBase = quote.FromRateToBase,
            PaidRateToBase = quote.ToRateToBase,
            RateValidFromUtc = quote.RateValidFromUtc,
            RoundingRuleVersion = quote.RuleVersion,
        };

        if (status == TransactionStatus.Completed)
        {
            transaction.ExecutedAtUtc = now;
            transaction.ResolvedById = userId;
            if (installment is not null) await ctx.MarkPaidIfCoveredAsync(installment, quote.FromAmount, ct);
        }

        ctx.Transactions.Add(transaction);

        contract.ModifiedAtUtc = now;   

        try
        {
            await ctx.SaveChangesCheckedAsync(ct);
        }
        catch (DbUpdateException)
        {
            if (key is not null && await FindExistingAsync(userId, key, ct) is { } duplicate) return duplicate;
            throw;
        }

        return new RecordTransactionCommandDto
        {
            Id = transaction.Id,
            Status = transaction.Status,
            PaidAmount = transaction.PaidAmount,
            PaidCurrencyCode = quote.ToCode,
            AppliedRate = transaction.AppliedRate,
            InstallmentStatus = installment?.Status,
            AlreadyRecorded = false
        };
    }

    private Task<RecordTransactionCommandDto?> FindExistingAsync(int userId, string key, CancellationToken ct) =>
        ctx.Transactions.AsNoTracking()
            .Where(t => t.RecordedById == userId && t.IdempotencyKey == key && !t.IsDeleted)
            .Select(t => new RecordTransactionCommandDto
            {
                Id = t.Id,
                Status = t.Status,
                PaidAmount = t.PaidAmount,
                PaidCurrencyCode = t.PaidCurrency.Code,   
                AppliedRate = t.AppliedRate,
                InstallmentStatus = t.Installment != null ? (InstallmentStatus?)t.Installment.Status : null,
                AlreadyRecorded = true
            })
            .FirstOrDefaultAsync(ct);
}