using RentFlow.Application.Modules.Listings.Common;
using RentFlow.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Sales.Commands.CompleteSale
{
    public sealed class CompleteSaleCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser, IListingLifecycle lifecycle)
     : IRequestHandler<CompleteSaleCommand, CompleteSaleCommandDto>
    {
        public async Task<CompleteSaleCommandDto> Handle(CompleteSaleCommand command, CancellationToken ct)
        {
            var sale = await ctx.Contracts
                .Include(c => c.Request).ThenInclude(r => r.Listing)
                .FirstOrDefaultAsync(c => c.Id == command.Id && c.ContractType == ContractType.Sale && !c.IsDeleted, ct);

            if (sale is null || (sale.SellerOrLandlordId != currentUser.UserId && !currentUser.IsAdmin))
                throw Problems.NotFound("Prodaja nije pronađena.");

            var listingStatus = await lifecycle.CompleteSaleAsync(sale, command.TransactionDate, ct);

            await ctx.SaveChangesCheckedAsync(ct);

            return new CompleteSaleCommandDto
            {
                Status = sale.Status,
                ListingStatus = listingStatus,
                TransactionDate = sale.CompletedOn!.Value
            };
        }
    }
}
