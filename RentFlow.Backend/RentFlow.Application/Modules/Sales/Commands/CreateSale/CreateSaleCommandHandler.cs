using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Properties.Common;
using RentFlow.Application.Modules.Sales.Common;
using RentFlow.Domain.Entities;
using RentFlow.Domain.Entities.Deals;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Sales.Commands.CreateSale;

public sealed class CreateSaleCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser, TimeProvider time)
    : IRequestHandler<CreateSaleCommand, CreateSaleCommandDto>
{
    public async Task<CreateSaleCommandDto> Handle(CreateSaleCommand command, CancellationToken ct)
    {
        var request = await ctx.Requests
            .Include(r => r.Listing).ThenInclude(l => l.Property)
            .Include(r => r.Requester)
            .FirstOrDefaultAsync(r => r.Id == command.RequestId && !r.IsDeleted, ct);

        if (request is null || (request.Listing.Property.OwnerId != currentUser.UserId && !currentUser.IsAdmin))
            throw Problems.NotFound("Zahtjev nije pronađen.");

        var listing = request.Listing;

        if (listing.ListingType != ListingType.Sale)
            throw Problems.Invalid("requestId", "Prodaja se može evidentirati samo za zahtjev za kupovinu.");
        if (request.Status != RequestStatus.Accepted)
            throw Problems.Invalid("requestId", "Prodaja se može evidentirati samo za prihvaćen zahtjev.");
        if (listing.Status != ListingStatus.Reserved)
            throw Problems.Invalid("requestId", "Oglas nije rezervisan za ovaj zahtjev.");
        if (!request.Requester.IsEnabled)
            throw Problems.Invalid("requestId", "Račun kupca je onemogućen.");

        if (await ctx.Contracts.AnyAsync(
                c => c.RequestId == request.Id && !c.IsDeleted && c.Status != ContractStatus.Terminated, ct))
            throw Problems.Conflict("Za ovaj zahtjev već postoji ugovor o kupoprodaji.");

        var price = command.Price ?? listing.Price;
        var currencyId = command.CurrencyId ?? listing.CurrencyId;

        var problems = SaleTermsRules.ValidatePrice(price, currencyId, listing.Price, listing.CurrencyId, listing.IsNegotiable);
        if (problems.Count > 0)
            throw new ValidationException(problems.Select(p => new ValidationFailure(p.Field, p.Message)));

        if (!await ctx.Currencies.AnyAsync(c => c.Id == currencyId, ct))
            throw Problems.Invalid("currencyId", "Odabrana valuta ne postoji.");

        var conflict = await ctx.FindContractConflictAsync(
            listing.PropertyId, ContractType.Sale, null, null, excludeContractId: 0, ct);
        if (conflict is not null) throw Problems.Conflict(conflict);

        var sale = new ContractEntity
        {
            RequestId = request.Id,
            ContractType = ContractType.Sale,
            SellerOrLandlordId = listing.Property.OwnerId,   
            BuyerOrTenantId = request.RequesterId,
            StartDate = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime),   
            EndDate = null,
            Amount = price,
            CurrencyId = currencyId,
            Status = ContractStatus.Draft
        };
        ctx.Contracts.Add(sale);

        try
        {
            await ctx.SaveChangesCheckedAsync(ct);
        }
        catch (DbUpdateException)
        {
            if (await ctx.Contracts.AnyAsync(
                    c => c.RequestId == request.Id && !c.IsDeleted && c.Status != ContractStatus.Terminated, ct))
                throw Problems.Conflict("Za ovaj zahtjev već postoji ugovor o kupoprodaji.");
            throw;
        }

        return new CreateSaleCommandDto { Id = sale.Id, Status = sale.Status };
    }
}