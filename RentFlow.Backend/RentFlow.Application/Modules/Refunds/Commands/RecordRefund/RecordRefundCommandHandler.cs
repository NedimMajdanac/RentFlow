using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Contracts.Documents;
using RentFlow.Application.Modules.Refunds.Common;
using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Domain.Entities;
using RentFlow.Domain.Entities.Finance;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Refunds.Commands.RecordRefund;

public sealed class RecordRefundCommandHandler(
    IAppDbContext ctx, IAppCurrentUser currentUser, ICurrencyConverter converter, TimeProvider time)
    : IRequestHandler<RecordRefundCommand, RecordRefundCommandDto>
{
    public async Task<RecordRefundCommandDto> Handle(RecordRefundCommand cmd, CancellationToken ct)
    {
        var userId = currentUser.UserId
                ?? throw new UnauthorizedAccessException("A signed-in user is required.");

        var key = string.IsNullOrWhiteSpace(cmd.IdempotencyKey)
            ? null
            : cmd.IdempotencyKey.Trim();

        if (key is not null && await FindExistingAsync(userId, key, ct) is { } existing)
            return existing;

        var payment = await ctx.Transactions
            .Include(t => t.Contract)
            .Include(t => t.Installment)
            .Include(t => t.PaidCurrency)
            .FirstOrDefaultAsync(t => t.Id == cmd.TransactionId && !t.IsDeleted, ct);

        var contract = payment?.Contract;
        var isReceiver = contract is not null && contract.BuyerOrTenantId != userId
                         && (contract.SellerOrLandlordId == userId || currentUser.IsAdmin);
        if (payment is null || contract is null || !isReceiver) throw Problems.NotFound("Uplata nije pronađena.");

        var status = cmd.Status ?? RefundStatus.Completed;
        if (status == RefundStatus.Failed)
            throw Problems.Invalid("status", "Povrat se ne može evidentirati kao neuspjeo. Odbijte povrat na čekanju.");

        var denied = RefundRules.CanRefund(payment.Status, contract.ContractType, contract.Status);
        if (denied is not null) throw Problems.Invalid("transactionId", denied);

        var now = time.GetUtcNow().UtcDateTime;
        var today = DateOnly.FromDateTime(now);

        var problems = new List<(string Field, string Message)>();
        problems.AddRange(RefundRules.ValidateAmount(cmd.Amount));
        problems.AddRange(RefundRules.ValidateDate(cmd.RefundDate, payment.PaymentDate, today));
        if (RefundRules.ValidateReason(cmd.Reason) is { } reasonError) problems.Add(("Reason", reasonError));
        if (problems.Count > 0)
            throw new ValidationException(problems.Select(p => new ValidationFailure(p.Field, p.Message)));

        var previous = await ctx.Refunds
            .Where(r => r.TransactionId == payment.Id && !r.IsDeleted && r.Status != RefundStatus.Failed)
            .Select(r => new { r.TransactionAmount, r.ContractAmount })
            .ToListAsync(ct);
        var usedPaid = previous.Sum(r => r.TransactionAmount);
        var usedContract = previous.Sum(r => r.ContractAmount);

        var remaining = PaymentMath.Remaining(payment.PaidAmount, usedPaid);
        if (cmd.Amount > remaining)
            throw Problems.Invalid("amount", remaining <= 0
                ? "Uplata je već u potpunosti vraćena."
                : $"Iznos je veći od preostalog za povrat ({ContractTexts.Money(remaining, payment.PaidCurrency.Code)}).");

        var quote = await converter.ConvertAsync(
            cmd.Amount, payment.PaidCurrencyId, cmd.RefundCurrencyId ?? payment.PaidCurrencyId, cmd.RefundDate, ct,
            fromField: "transactionId", toField: "refundCurrencyId");

        var integrity = ConversionVerifier.Check(ConversionSnapshot.From(quote, cmd.RefundDate));
        if (integrity.Count > 0)
            throw new InvalidOperationException("The conversion did not pass its own integrity check: " + string.Join(" ", integrity));

        var contractAmount = RefundMath.ContractEffect(
            payment.PaidAmount, payment.OriginalAmount, usedPaid, usedContract, cmd.Amount);

        var refund = new RefundEntity
        {
            TransactionId = payment.Id,
            Amount = quote.ToAmount,
            CurrencyId = quote.ToCurrencyId,
            ExchangeRateId = quote.ExchangeRateId,           
            AppliedRate = quote.Rate,
            Status = status,
            RefundDate = cmd.RefundDate,
            TransactionAmount = quote.FromAmount,
            ContractAmount = contractAmount,
            Reason = cmd.Reason!.Trim(),
            CreatedById = userId,
            IdempotencyKey = key,
            BaseCurrencyCode = quote.BaseCode,
            SourceRateToBase = quote.FromRateToBase,
            RefundRateToBase = quote.ToRateToBase,
            RateValidFromUtc = quote.RateValidFromUtc,
            RoundingRuleVersion = quote.RuleVersion
        };

        if (status == RefundStatus.Completed)
        {
            refund.ExecutedAtUtc = now;
            refund.ResolvedById = userId;

            if (payment.Installment is not null)
                await ctx.SyncInstallmentStatusAsync(payment.Installment, 0m, contractAmount, ct);
        }

        ctx.Refunds.Add(refund);

        contract.ModifiedAtUtc = now;   

        try
        {
            await ctx.SaveChangesCheckedAsync(ct);
        }
        catch (DbUpdateException)
        {
            if (key is not null && await FindExistingAsync(userId, key, ct) is { } duplicate)
                return duplicate;
            throw;
        }

        return new RecordRefundCommandDto
        {
            Id = refund.Id,
            Status = refund.Status,
            Amount = refund.Amount,
            CurrencyCode = quote.ToCode,
            AppliedRate = refund.AppliedRate,
            RemainingRefundable = remaining - cmd.Amount,
            PaymentCurrencyCode = payment.PaidCurrency.Code,
            InstallmentStatus = payment.Installment?.Status,
            AlreadyRecorded = false
        };
    }

    private Task<RecordRefundCommandDto?> FindExistingAsync(int userId, string key, CancellationToken ct) =>
        ctx.Refunds.AsNoTracking()
            .Where(r => r.CreatedById == userId && r.IdempotencyKey == key && !r.IsDeleted)
            .Select(r => new RecordRefundCommandDto
            {
                Id = r.Id,
                Status = r.Status,
                Amount = r.Amount,
                CurrencyCode = r.Currency.Code,   
                AppliedRate = r.AppliedRate,
                RemainingRefundable = r.Transaction.PaidAmount
                    - r.Transaction.Refunds.Where(x => !x.IsDeleted && x.Status != RefundStatus.Failed).Sum(x => x.TransactionAmount),
                PaymentCurrencyCode = r.Transaction.PaidCurrency.Code,
                InstallmentStatus = r.Transaction.Installment != null ? (InstallmentStatus?)r.Transaction.Installment.Status : null,
                AlreadyRecorded = true
            })
            .FirstOrDefaultAsync(ct);
}