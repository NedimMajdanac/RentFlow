using RentFlow.Application.Modules.Refunds.Common;
using RentFlow.Application.Modules.Transactions.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Refunds.Queries.GetRefundById
{
    public sealed class GetRefundByIdQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<GetRefundByIdQuery, RefundDetailsDto>
    {
        public async Task<RefundDetailsDto> Handle(GetRefundByIdQuery query, CancellationToken ct)
        {
            var userId = currentUser.UserId
                ?? throw new UnauthorizedAccessException("A signed-in user is required.");
            var isAdmin = currentUser.IsAdmin;

            var refund = await ctx.Refunds.AsNoTracking()
                .Where(r => r.Id == query.Id && !r.IsDeleted
                         && (r.Transaction.Contract.SellerOrLandlordId == userId
                             || r.Transaction.Contract.BuyerOrTenantId == userId || isAdmin))
                .Select(RefundProjections.Item(userId, isAdmin))
                .FirstOrDefaultAsync(ct)
                ?? throw Problems.NotFound("Povrat nije pronađen.");

            var snapshot = new ConversionSnapshot(
                refund.Conversion.BaseCurrencyCode,
                refund.PaymentCurrencyCode, refund.TransactionAmount, refund.Conversion.SourceRateToBase,
                refund.CurrencyCode, refund.Amount, refund.Conversion.RefundRateToBase,
                refund.AppliedRate, refund.RefundDate, refund.Conversion.ExchangeRateId,
                refund.Conversion.RateValidFromUtc, refund.Conversion.RuleVersion);

            var problems = ConversionVerifier.Check(snapshot);

            ConversionExplainer.Steps(snapshot, "povrata");

            return new RefundDetailsDto
            {
                Refund = refund,
                Formula = ConversionExplainer.Formula(snapshot),
                Steps = ConversionExplainer.Steps(snapshot),
                Verified = problems.Count == 0,
                Problems = problems
            };
        }
    }
}
