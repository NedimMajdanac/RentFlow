using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Transactions.Queries.GetMyTransactions
{
    public sealed class GetMyTransactionsQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
        : IRequestHandler<GetMyTransactionsQuery, PageResult<TransactionItemDto>>
    {
        public async Task<PageResult<TransactionItemDto>> Handle(GetMyTransactionsQuery request, CancellationToken ct)
        {
            var userId = currentUser.UserId
                ?? throw new UnauthorizedAccessException("An authenticated user is required.");

            var isAdmin = currentUser.IsAdmin;

            var query = ctx.Transactions.AsNoTracking()
                .Where(t => !t.IsDeleted && (t.Contract.SellerOrLandlordId == userId || t.Contract.BuyerOrTenantId == userId));

            query = request.Role switch
            {
                TransactionRole.Received => query.Where(t => t.Contract.SellerOrLandlordId == userId),
                TransactionRole.Paid => query.Where(t => t.Contract.BuyerOrTenantId == userId),
                _ => query
            };

            if (request.Status is { } status) query = query.Where(t => t.Status == status);
            if (request.Purpose is { } purpose) query = query.Where(t => t.Purpose == purpose);
            if (request.ContractId is { } contractId) query = query.Where(t => t.ContractId == contractId);
            if (request.From is { } from) query = query.Where(t => t.PaymentDate >= from);
            if (request.To is { } to) query = query.Where(t => t.PaymentDate <= to);

            var total = await query.CountAsync(ct);

            var items = await query
                .OrderBy(t => t.Status == TransactionStatus.Pending ? 0 : 1)
                .ThenByDescending(t => t.PaymentDate).ThenByDescending(t => t.Id)
                .Skip((request.PageNumber - 1) * request.PageSize)
                .Take(request.PageSize)
                .Select(TransactionProjections.Item(userId, isAdmin))
                .ToListAsync(ct);

            return new PageResult<TransactionItemDto>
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
