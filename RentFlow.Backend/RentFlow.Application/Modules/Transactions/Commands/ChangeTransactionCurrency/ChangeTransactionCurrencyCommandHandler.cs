using RentFlow.Application.Modules.Contracts.Documents;
using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Domain.Entities.Finance;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Transactions.Commands.ChangeTransactionCurrency
{
    public sealed class ChangeTransactionCurrencyCommandHandler(
    IAppDbContext ctx, IAppCurrentUser currentUser, ICurrencyConverter converter, TimeProvider time)
    : IRequestHandler<ChangeTransactionCurrencyCommand, ChangeTransactionCurrencyCommandDto>
    {
        public async Task<ChangeTransactionCurrencyCommandDto> Handle(ChangeTransactionCurrencyCommand cmd, CancellationToken ct)
        {
            var userId = currentUser.UserId ?? throw new UnauthorizedException("Current user is not authenticated.");

            var transaction = await ctx.Transactions
                .Include(t => t.Contract)
                .Include(t => t.PaidCurrency)
                .FirstOrDefaultAsync(t => t.Id == cmd.TransactionId && !t.IsDeleted, ct);

            var contract = transaction?.Contract;
            var isParty = contract is not null
                          && (contract.SellerOrLandlordId == userId || contract.BuyerOrTenantId == userId || currentUser.IsAdmin);
            if (transaction is null || contract is null || !isParty) throw Problems.NotFound("Uplata nije pronađena.");

            var denied = CurrencyChangeRules.CanChange(transaction.Status);
            if (denied is not null) throw Problems.Invalid("status", denied);

            var selection = CurrencyChangeRules.ValidateSelection(transaction.PaidCurrencyId, cmd.PaidCurrencyId);
            if (selection is not null) throw Problems.Invalid("paidCurrencyId", selection);

            if (CurrencyChangeRules.ValidateNote(cmd.Note) is { } noteError) throw Problems.Invalid("note", noteError);

            var quote = await converter.ConvertAsync(
                transaction.OriginalAmount, transaction.OriginalCurrencyId, cmd.PaidCurrencyId, transaction.PaymentDate, ct);

            if (!PaymentReview.Matches(cmd.ExpectedPaidAmount, null, quote.ToAmount, quote.ToCurrencyId))
                throw Problems.Conflict(
                    $"Preračun se promijenio: uplata sada iznosi {ContractTexts.Money(quote.ToAmount, quote.ToCode)}. " +
                    "Pregledajte novi iznos i potvrdite ponovo.");

            var integrity = ConversionVerifier.Check(ConversionSnapshot.From(quote, transaction.PaymentDate));
            if (integrity.Count > 0)
                throw new InvalidOperationException("The conversion did not pass its own integrity check: " + string.Join(" ", integrity));

            var now = time.GetUtcNow().UtcDateTime;

            var previousCode = transaction.PaidCurrency.Code;   
            var previousAmount = transaction.PaidAmount;
            var previousRate = transaction.AppliedRate;

            ctx.TransactionCurrencyChanges.Add(new TransactionCurrencyChangeEntity
            {
                TransactionId = transaction.Id,
                ChangedById = userId,
                PreviousPaidCurrencyId = transaction.PaidCurrencyId,
                PreviousPaidAmount = transaction.PaidAmount,
                PreviousAppliedRate = transaction.AppliedRate,
                PreviousPaidRateToBase = transaction.PaidRateToBase,
                NewPaidCurrencyId = quote.ToCurrencyId,
                NewPaidAmount = quote.ToAmount,
                NewAppliedRate = quote.Rate,
                NewPaidRateToBase = quote.ToRateToBase,
                Note = cmd.Note.TrimToNull()
            });

            transaction.PaidCurrencyId = quote.ToCurrencyId;
            transaction.PaidAmount = quote.ToAmount;
            transaction.AppliedRate = quote.Rate;
            transaction.ExchangeRateId = quote.ExchangeRateId;      
            transaction.BaseCurrencyCode = quote.BaseCode;
            transaction.OriginalRateToBase = quote.FromRateToBase;
            transaction.PaidRateToBase = quote.ToRateToBase;
            transaction.RateValidFromUtc = quote.RateValidFromUtc;
            transaction.RoundingRuleVersion = quote.RuleVersion;

            contract.ModifiedAtUtc = now;   

            await ctx.SaveChangesCheckedAsync(ct);

            return new ChangeTransactionCurrencyCommandDto
            {
                TransactionId = transaction.Id,
                PreviousCurrencyCode = previousCode,
                PreviousPaidAmount = previousAmount,
                PreviousAppliedRate = previousRate,
                CurrencyCode = quote.ToCode,
                PaidAmount = quote.ToAmount,
                AppliedRate = quote.Rate,
                ChangedAtUtc = now
            };
        }
    }
}
