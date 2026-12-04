using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Contracts.Common;

namespace RentFlow.Application.Modules.Contracts.Queries.GetMyContracts;

public sealed class GetMyContractsQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<GetMyContractsQuery, PageResult<GetMyContractsQueryDto>>
{
    public async Task<PageResult<GetMyContractsQueryDto>> Handle(GetMyContractsQuery request, CancellationToken ct)
    {
        var userId = currentUser.UserId;

        var query = ctx.Contracts.AsNoTracking()
            .Where(c => !c.IsDeleted && (c.SellerOrLandlordId == userId || c.BuyerOrTenantId == userId));

        query = request.Role switch
        {
            ContractRole.Landlord => query.Where(c => c.SellerOrLandlordId == userId),
            ContractRole.Tenant => query.Where(c => c.BuyerOrTenantId == userId),
            _ => query
        };

        if (request.Status is { } status) query = query.Where(c => c.Status == status);
        if (request.Type is { } type) query = query.Where(c => c.ContractType == type);
        if (request.PropertyId is { } propertyId) query = query.Where(c => c.Request.Listing.PropertyId == propertyId);

        var total = await query.CountAsync(ct);

        var rows = await query
            .OrderBy(c => c.Status == Domain.Enums.ContractStatus.Active ? 0 : c.Status == Domain.Enums.ContractStatus.Draft ? 1 : 2)
            .ThenByDescending(c => c.CreatedAtUtc).ThenByDescending(c => c.Id)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(c => new
            {
                c.Id,
                c.ContractType,
                c.Status,
                c.StartDate,
                c.EndDate,
                c.Amount,
                c.Deposit,
                c.CreatedAtUtc,
                CurrencyCode = c.Currency.Code,   
                IsLandlord = c.SellerOrLandlordId == userId,
                OtherName = c.SellerOrLandlordId == userId
                    ? c.BuyerOrTenant.Firstname + " " + c.BuyerOrTenant.Lastname
                    : c.SellerOrLandlord.Firstname + " " + c.SellerOrLandlord.Lastname,
                Property = new ContractPropertyDto
                {
                    PropertyId = c.Request.Listing.PropertyId,
                    ListingId = c.Request.ListingId,
                    Title = c.Request.Listing.Title,
                    Address = c.Request.Listing.Property.Address,
                    CityName = c.Request.Listing.Property.City.Name,
                    PropertyType = c.Request.Listing.Property.PropertyType,
                    MainImageUrl = c.Request.Listing.Property.Images
                        .Where(i => !i.IsDeleted)
                        .OrderByDescending(i => i.IsMain).ThenBy(i => i.SortOrder)
                        .Select(i => i.Url).FirstOrDefault()
                }
            })
            .ToListAsync(ct);

        var items = rows.Select(x => new GetMyContractsQueryDto
        {
            Id = x.Id,
            ContractType = x.ContractType,
            Status = x.Status,
            StartDate = x.StartDate,
            EndDate = x.EndDate,
            Amount = x.Amount,
            CurrencyCode = x.CurrencyCode,
            Deposit = x.Deposit,
            CreatedAtUtc = x.CreatedAtUtc,
            IsLandlord = x.IsLandlord,
            OtherPartyName = x.OtherName,
            Property = x.Property
        }).ToList();

        return new PageResult<GetMyContractsQueryDto>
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