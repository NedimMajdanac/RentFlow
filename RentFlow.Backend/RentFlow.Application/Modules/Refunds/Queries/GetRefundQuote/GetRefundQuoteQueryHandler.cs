using RentFlow.Application.Modules.Transactions.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Refunds.Queries.GetRefundQuote
{
    public sealed class GetRefundQuoteQueryHandler(
    IAppDbContext ctx, IAppCurrentUser currentUser, ICurrencyConverter converter, TimeProvider time)
    : IRequestHandler<GetRefundQuoteQuery, RefundQuoteDto>
    {
        public async Task<RefundQuoteDto> Handle(GetRefundQuoteQuery query, CancellationToken ct)
        {
            var userId = currentUser.UserId;

            var payment = await ctx.Transactions.AsNoTracking()
                .Where(t => t.Id == query.TransactionId && !t.IsDeleted
                         && t.Contract.BuyerOrTenantId != userId
                         && (t.Contract.SellerOrLandlordId == userId || currentUser.IsAdmin))
                .Select(t => new { t.PaidCurrencyId })
                .FirstOrDefaultAsync(ct)
                ?? throw Problems.NotFound("Uplata nije pronađena.");

            var date = query.RefundDate ?? DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
            var q = await converter.ConvertAsync(
                query.Amount, payment.PaidCurrencyId, query.RefundCurrencyId ?? payment.PaidCurrencyId, date, ct,
                fromField: "transactionId", toField: "refundCurrencyId");

            return new RefundQuoteDto
            {
                Amount = q.FromAmount,
                PaymentCurrencyCode = q.FromCode,
                RefundAmount = q.ToAmount,
                RefundCurrencyCode = q.ToCode,
                AppliedRate = q.Rate,
                SameCurrency = q.SameCurrency,
                RateValidFromUtc = q.RateValidFromUtc,
                BaseCurrencyCode = q.BaseCode,
                Steps = ConversionExplainer.Steps(ConversionSnapshot.From(q, date), "povrata")
            };
        }
    }
}
