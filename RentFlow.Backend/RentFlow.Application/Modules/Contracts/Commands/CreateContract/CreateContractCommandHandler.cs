using FluentValidation;
using FluentValidation.Results;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Contracts.Common;
using RentFlow.Application.Modules.Properties.Common;
using RentFlow.Domain.Entities;
using RentFlow.Domain.Entities.Deals;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Contracts.Commands.CreateContract;

public sealed class CreateContractCommandHandler(IAppDbContext ctx, IAppCurrentUser currentUser, TimeProvider time)
    : IRequestHandler<CreateContractCommand, CreateContractCommandDto>
{
    public async Task<CreateContractCommandDto> Handle(CreateContractCommand command, CancellationToken ct)
    {
        var userId = currentUser.UserId;

        var request = await ctx.Requests
            .Include(r => r.Listing).ThenInclude(l => l.Property)
            .Include(r => r.Requester)
            .FirstOrDefaultAsync(r => r.Id == command.RequestId && !r.IsDeleted, ct);

        if (request is null || (request.Listing.Property.OwnerId != userId && !currentUser.IsAdmin))
            throw Problems.NotFound("Zahtjev nije pronađen.");

        var listing = request.Listing;

        if (listing.ListingType != ListingType.Rent)
            throw Problems.Invalid("requestId", "Ugovor o najmu se može napraviti samo za zahtjev za najam.");
        if (request.Status != RequestStatus.Accepted)
            throw Problems.Invalid("requestId", "Ugovor se može napraviti samo za prihvaćen zahtjev.");
        if (listing.Status != ListingStatus.Reserved)
            throw Problems.Invalid("requestId", "Oglas nije rezervisan za ovaj zahtjev.");
        if (!request.Requester.IsEnabled)
            throw Problems.Invalid("requestId", "Račun najmoprimca je onemogućen.");

        var existing = await ctx.Contracts.AnyAsync(
            c => c.RequestId == request.Id && !c.IsDeleted && c.Status != ContractStatus.Terminated, ct);
        if (existing) throw Problems.Conflict("Za ovaj zahtjev već postoji ugovor.");

        var start = command.StartDate ?? request.DesiredStartDate;
        var end = command.EndDate ?? request.DesiredEndDate;
        var amount = command.Amount ?? listing.Price;
        var currencyId = command.CurrencyId ?? listing.CurrencyId;
        var deposit = command.Deposit ?? listing.Deposit;

        if (start is null) throw Problems.Invalid("startDate", "Unesite početak najma.");
        if (end is null) throw Problems.Invalid("endDate", "Unesite kraj najma.");

        var today = DateOnly.FromDateTime(time.GetUtcNow().UtcDateTime);
        var problems = ContractTermsRules.Validate(start.Value, end.Value, amount, deposit, today);
        if (problems.Count > 0)
            throw new ValidationException(problems.Select(p => new ValidationFailure(p.Field, p.Message)));

        if (!await ctx.Currencies.AnyAsync(c => c.Id == currencyId, ct))
            throw Problems.Invalid("currencyId", "Odabrana valuta ne postoji.");

        var conflict = await ctx.FindContractConflictAsync(
            listing.PropertyId, ContractType.Rent, start, end, excludeContractId: 0, ct);
        if (conflict is not null) throw Problems.Conflict(conflict);

        var contract = new ContractEntity
        {
            RequestId = request.Id,
            ContractType = ContractType.Rent,
            SellerOrLandlordId = listing.Property.OwnerId, 
            BuyerOrTenantId = request.RequesterId,
            StartDate = start.Value,
            EndDate = end.Value,
            Amount = amount,
            CurrencyId = currencyId,
            Deposit = deposit,
            Status = ContractStatus.Draft
        };
        ctx.Contracts.Add(contract);

        try
        {
            await ctx.SaveChangesCheckedAsync(ct);
        }
        catch (DbUpdateException)
        {
            if (await ctx.Contracts.AnyAsync(
                    c => c.RequestId == request.Id && !c.IsDeleted && c.Status != ContractStatus.Terminated, ct))
                throw Problems.Conflict("Za ovaj zahtjev već postoji ugovor.");
            throw;
        }

        return new CreateContractCommandDto { Id = contract.Id, Status = contract.Status };
    }
}