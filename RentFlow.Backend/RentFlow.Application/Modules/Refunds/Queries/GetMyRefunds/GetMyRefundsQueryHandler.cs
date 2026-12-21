using RentFlow.Application.Modules.Refunds.Common;
using RentFlow.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Refunds.Queries.GetMyRefunds
{
    public sealed class GetMyRefundsQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<GetMyRefundsQuery, PageResult<RefundItemDto>>
    {
        public async Task<PageResult<RefundItemDto>> Handle(GetMyRefundsQuery request, CancellationToken ct)
        {
            var userId = currentUser.UserId
                ?? throw new UnauthorizedAccessException("A signed-in user is required.");
            var isAdmin = currentUser.IsAdmin;

            var query = ctx.Refunds.AsNoTracking()
                .Where(r => !r.IsDeleted
                         && (r.Transaction.Contract.SellerOrLandlordId == userId || r.Transaction.Contract.BuyerOrTenantId == userId));

            query = request.Role switch
            {
                RefundRole.Issued => query.Where(r => r.Transaction.Contract.SellerOrLandlordId == userId),
                RefundRole.Received => query.Where(r => r.Transaction.Contract.BuyerOrTenantId == userId),
                _ => query
            };

            if (request.Status is { } status) query = query.Where(r => r.Status == status);
            if (request.TransactionId is { } transactionId) query = query.Where(r => r.TransactionId == transactionId);
            if (request.ContractId is { } contractId) query = query.Where(r => r.Transaction.ContractId == contractId);
            if (request.From is { } from) query = query.Where(r => r.RefundDate >= from);
            if (request.To is { } to) query = query.Where(r => r.RefundDate <= to);

            var total = await query.CountAsync(ct);

            var items = await query
                .OrderBy(r => r.Status == RefundStatus.Pending ? 0 : 1)
                .ThenByDescending(r => r.RefundDate).ThenByDescending(r => r.Id)
                .Skip((request.PageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
                .Select(RefundProjections.Item(userId, isAdmin))
                .ToListAsync(ct);

            return new PageResult<RefundItemDto>
            {
                Items = items,
                PageSize = request.PageSize,
                CurrentPage = request.PageNumber,
                IncludedTotal = true,
                TotalItems = total,
                TotalPages = (int)Math.Ceiling(total / (double)request.PageSize)
            };
        }
    }
}
