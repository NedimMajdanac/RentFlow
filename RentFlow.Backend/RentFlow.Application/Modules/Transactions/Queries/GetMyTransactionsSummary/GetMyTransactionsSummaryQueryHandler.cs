using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Transactions.Queries.GetMyTransactionsSummary
{
    public sealed class GetMyTransactionsSummaryQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<GetMyTransactionsSummaryQuery, GetMyTransactionsSummaryQueryDto>
    {
        public async Task<GetMyTransactionsSummaryQueryDto> Handle(GetMyTransactionsSummaryQuery request, CancellationToken ct)
        {
            var userId = currentUser.UserId;
            var all = ctx.Transactions.AsNoTracking().Where(t => !t.IsDeleted);

            var received = all.Where(t => t.Contract.SellerOrLandlordId == userId);
            var paid = all.Where(t => t.Contract.BuyerOrTenantId == userId);

            return new GetMyTransactionsSummaryQueryDto
            {
                PendingToConfirm = await received.CountAsync(t => t.Status == TransactionStatus.Pending, ct),
                PendingAnnounced = await paid.CountAsync(t => t.Status == TransactionStatus.Pending, ct),
                Received = await Totals(received, ct),
                Paid = await Totals(paid, ct)
            };
        }

        private static async Task<List<CurrencyTotalDto>> Totals(IQueryable<Domain.Entities.Finance.TransactionEntity> query, CancellationToken ct)
        {
            var rows = await query
                .Where(t => t.Status == TransactionStatus.Completed)
                .GroupBy(t => t.PaidCurrency.Code)   
                .Select(g => new CurrencyTotalDto { CurrencyCode = g.Key, Amount = g.Sum(t => t.PaidAmount) })
                .ToListAsync(ct);

            return rows.OrderBy(r => r.CurrencyCode).ToList();
        }
    }
}
