using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Domain.Entities.Finance;
using RentFlow.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Refunds.Queries.GetMyRefundsSummary
{
    public sealed class GetMyRefundsSummaryQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<GetMyRefundsSummaryQuery, GetMyRefundsSummaryQueryDto>
    {
        public async Task<GetMyRefundsSummaryQueryDto> Handle(GetMyRefundsSummaryQuery request, CancellationToken ct)
        {
            var userId = currentUser.UserId;

            var mine = ctx.Refunds.AsNoTracking()
                .Where(r => !r.IsDeleted
                         && (r.Transaction.Contract.SellerOrLandlordId == userId || r.Transaction.Contract.BuyerOrTenantId == userId));

            var counts = await mine.GroupBy(r => r.Status)
                .Select(g => new { Status = g.Key, Count = g.Count() })
                .ToListAsync(ct);

            int Of(RefundStatus s) => counts.FirstOrDefault(c => c.Status == s)?.Count ?? 0;

            return new GetMyRefundsSummaryQueryDto
            {
                Total = counts.Sum(c => c.Count),
                Pending = Of(RefundStatus.Pending),
                Completed = Of(RefundStatus.Completed),
                Failed = Of(RefundStatus.Failed),
                Issued = await Totals(mine.Where(r => r.Transaction.Contract.SellerOrLandlordId == userId), ct),
                Received = await Totals(mine.Where(r => r.Transaction.Contract.BuyerOrTenantId == userId), ct)
            };
        }

        private static async Task<List<CurrencyTotalDto>> Totals(IQueryable<RefundEntity> query, CancellationToken ct)
        {
            var rows = await query
                .Where(r => r.Status == RefundStatus.Completed)
                .GroupBy(r => r.Currency.Code)   
                .Select(g => new CurrencyTotalDto { CurrencyCode = g.Key, Amount = g.Sum(r => r.Amount) })
                .ToListAsync(ct);

            return rows.OrderBy(r => r.CurrencyCode).ToList();
        }
    }
}
