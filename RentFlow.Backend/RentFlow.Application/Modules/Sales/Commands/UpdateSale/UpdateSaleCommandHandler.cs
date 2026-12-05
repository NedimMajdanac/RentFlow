using FluentValidation.Results;
using RentFlow.Application.Modules.Sales.Common;
using RentFlow.Domain.Enums;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Sales.Commands.UpdateSale
{
    public sealed class UpdateSaleCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<UpdateSaleCommand>
    {
        public async Task Handle(UpdateSaleCommand command, CancellationToken ct)
        {
            var sale = await ctx.Contracts
                .Include(c => c.Request).ThenInclude(r => r.Listing)
                .FirstOrDefaultAsync(c => c.Id == command.Id && c.ContractType == ContractType.Sale && !c.IsDeleted, ct);

            if (sale is null || (sale.SellerOrLandlordId != currentUser.UserId && !currentUser.IsAdmin))
                throw Problems.NotFound("Prodaja nije pronađena.");

            if (sale.Status != ContractStatus.Draft)
                throw Problems.Invalid("status", "Cijena se može mijenjati samo dok je ugovor u pripremi.");

            var listing = sale.Request.Listing;
            var problems = SaleTermsRules.ValidatePrice(
                command.Price, command.CurrencyId, listing.Price, listing.CurrencyId, listing.IsNegotiable);
            if (problems.Count > 0)
                throw new ValidationException(problems.Select(p => new ValidationFailure(p.Field, p.Message)));

            if (!await ctx.Currencies.AnyAsync(c => c.Id == command.CurrencyId, ct))
                throw Problems.Invalid("currencyId", "Odabrana valuta ne postoji.");

            sale.Amount = command.Price;
            sale.CurrencyId = command.CurrencyId;
            await ctx.SaveChangesCheckedAsync(ct);
        }
    }
}
