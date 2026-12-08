using RentFlow.Application.Modules.Transactions.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Transactions.Queries.GetTransactionById
{
    public sealed class GetTransactionByIdQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<GetTransactionByIdQuery, TransactionItemDto>
    {
        public async Task<TransactionItemDto> Handle(
            GetTransactionByIdQuery query,
            CancellationToken ct)
        {
            var userId = currentUser.UserId
                ?? throw new UnauthorizedAccessException("A valid user is required.");

            var isAdmin = currentUser.IsAdmin;

            return await ctx.Transactions
                    .AsNoTracking()
                    .Where(t => t.Id == query.Id
                             && !t.IsDeleted
                             && (t.Contract.SellerOrLandlordId == userId
                                 || t.Contract.BuyerOrTenantId == userId
                                 || isAdmin))
                    .Select(TransactionProjections.Item(userId, isAdmin))
                    .FirstOrDefaultAsync(ct)
                ?? throw Problems.NotFound("Uplata nije pronađena.");
        }
    }
}
