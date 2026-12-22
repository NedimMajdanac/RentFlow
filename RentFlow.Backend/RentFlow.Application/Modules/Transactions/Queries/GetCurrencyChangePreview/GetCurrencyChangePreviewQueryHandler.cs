using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Application.Modules.Transactions.Queries.GetPaymentQuote;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Transactions.Queries.GetCurrencyChangePreview
{
    public sealed class GetCurrencyChangePreviewQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser, ICurrencyConverter converter)
    : IRequestHandler<GetCurrencyChangePreviewQuery, CurrencyChangePreviewDto>
    {
        public async Task<CurrencyChangePreviewDto> Handle(GetCurrencyChangePreviewQuery query, CancellationToken ct)
        {
            var userId = currentUser.UserId;

            var t = await ctx.Transactions.AsNoTracking()
                .Where(x => x.Id == query.TransactionId && !x.IsDeleted
                         && (x.Contract.SellerOrLandlordId == userId || x.Contract.BuyerOrTenantId == userId || currentUser.IsAdmin))
                .Select(x => new
                {
                    x.Id,
                    x.Status,
                    x.PaymentDate,
                    x.OriginalAmount,
                    x.OriginalCurrencyId,
                    x.PaidCurrencyId,
                    x.PaidAmount,
                    x.AppliedRate,
                    PaidCode = x.PaidCurrency.Code   
                })
                .FirstOrDefaultAsync(ct)
                ?? throw Problems.NotFound("Uplata nije pronađena.");

            var current = new CurrentConversionDto
            {
                PaidCurrencyId = t.PaidCurrencyId,
                PaidCurrencyCode = t.PaidCode,
                PaidAmount = t.PaidAmount,
                AppliedRate = t.AppliedRate
            };

            var denied = CurrencyChangeRules.CanChange(t.Status);
            if (denied is not null)
                return new CurrencyChangePreviewDto { CanChange = false, CannotChangeReason = denied, Current = current, IsChange = false, Proposed = null };

            if (CurrencyChangeRules.ValidateSelection(t.PaidCurrencyId, query.PaidCurrencyId) is not null)
                return new CurrencyChangePreviewDto { CanChange = true, CannotChangeReason = null, Current = current, IsChange = false, Proposed = null };

            var q = await converter.ConvertAsync(t.OriginalAmount, t.OriginalCurrencyId, query.PaidCurrencyId, t.PaymentDate, ct);
            var snapshot = ConversionSnapshot.From(q, t.PaymentDate);

            return new CurrencyChangePreviewDto
            {
                CanChange = true,
                CannotChangeReason = null,
                Current = current,
                IsChange = true,
                Proposed = new PaymentQuoteDto
                {
                    OriginalAmount = q.FromAmount,
                    OriginalCurrencyCode = q.FromCode,
                    PaidAmount = q.ToAmount,
                    PaidCurrencyCode = q.ToCode,
                    AppliedRate = q.Rate,
                    SameCurrency = q.SameCurrency,
                    RateValidFromUtc = q.RateValidFromUtc,
                    BaseCurrencyCode = q.BaseCode,
                    OriginalRateToBase = q.FromRateToBase,
                    PaidRateToBase = q.ToRateToBase,
                    Steps = ConversionExplainer.Steps(snapshot)
                }
            };
        }
    }
}
