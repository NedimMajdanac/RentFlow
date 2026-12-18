using RentFlow.Application.Modules.Transactions.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Transactions.Queries.GetTransactionConversion
{
    public sealed class GetTransactionConversionQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<GetTransactionConversionQuery, TransactionConversionDto>
    {
        public async Task<TransactionConversionDto> Handle(GetTransactionConversionQuery query, CancellationToken ct)
        {
            var userId = currentUser.UserId;
            var isAdmin = currentUser.IsAdmin;

            var t = await ctx.Transactions.AsNoTracking()
                .Where(x => x.Id == query.TransactionId && !x.IsDeleted
                         && (x.Contract.SellerOrLandlordId == userId || x.Contract.BuyerOrTenantId == userId || isAdmin))
                .Select(x => new
                {
                    x.Id,
                    x.ContractId,
                    x.BaseCurrencyCode,
                    x.OriginalAmount,
                    x.OriginalRateToBase,
                    x.PaidAmount,
                    x.PaidRateToBase,
                    x.AppliedRate,
                    x.PaymentDate,
                    x.ExchangeRateId,
                    x.RateValidFromUtc,
                    x.RoundingRuleVersion,
                    OriginalCode = x.OriginalCurrency.Code,   
                    PaidCode = x.PaidCurrency.Code
                })
                .FirstOrDefaultAsync(ct)
                ?? throw Problems.NotFound("Uplata nije pronađena.");

            var snapshot = new ConversionSnapshot(
                t.BaseCurrencyCode, t.OriginalCode, t.OriginalAmount, t.OriginalRateToBase,
                t.PaidCode, t.PaidAmount, t.PaidRateToBase, t.AppliedRate,
                t.PaymentDate, t.ExchangeRateId, t.RateValidFromUtc, t.RoundingRuleVersion);

            var problems = ConversionVerifier.Check(snapshot);

            return new TransactionConversionDto
            {
                TransactionId = t.Id,
                ContractId = t.ContractId,
                Converted = !snapshot.SameCurrency,
                BaseCurrencyCode = t.BaseCurrencyCode,
                OriginalAmount = t.OriginalAmount,
                OriginalCurrencyCode = t.OriginalCode,
                OriginalRateToBase = t.OriginalRateToBase,
                PaidAmount = t.PaidAmount,
                PaidCurrencyCode = t.PaidCode,
                PaidRateToBase = t.PaidRateToBase,
                AppliedRate = t.AppliedRate,
                RateDate = t.PaymentDate,
                RateValidFromUtc = t.RateValidFromUtc,
                ExchangeRateId = t.ExchangeRateId,
                RuleVersion = t.RoundingRuleVersion,
                Formula = ConversionExplainer.Formula(snapshot),
                Steps = ConversionExplainer.Steps(snapshot),
                Verified = problems.Count == 0,
                RecalculatedAmount = ConversionVerifier.Recalculate(snapshot),
                Problems = problems
            };
        }
    }
}
