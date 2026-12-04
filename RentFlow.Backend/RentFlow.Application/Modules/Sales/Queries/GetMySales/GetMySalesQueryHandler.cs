using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Contracts.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Sales.Queries.GetMySales;

public sealed class GetMySalesQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<GetMySalesQuery, PageResult<GetMySalesQueryDto>>
{
    public async Task<PageResult<GetMySalesQueryDto>> Handle(GetMySalesQuery request, CancellationToken ct)
    {
        var userId = currentUser.UserId;

        var query = ctx.Contracts.AsNoTracking()
            .Where(c => !c.IsDeleted && c.ContractType == ContractType.Sale
                     && (c.SellerOrLandlordId == userId || c.BuyerOrTenantId == userId));

        query = request.Role switch
        {
            SaleRole.Seller => query.Where(c => c.SellerOrLandlordId == userId),
            SaleRole.Buyer => query.Where(c => c.BuyerOrTenantId == userId),
            _ => query
        };

        if (request.Status is { } status) query = query.Where(c => c.Status == status);
        if (request.PropertyId is { } propertyId) query = query.Where(c => c.Request.Listing.PropertyId == propertyId);

        var total = await query.CountAsync(ct);

        var rows = await query
            .OrderBy(c => c.Status == ContractStatus.Active ? 0 : c.Status == ContractStatus.Draft ? 1 : 2)
            .ThenByDescending(c => c.CreatedAtUtc).ThenByDescending(c => c.Id)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(c => new
            {
                c.Id,
                c.Status,
                c.Amount,
                c.StartDate,
                c.CompletedOn,
                c.CreatedAtUtc,
                CurrencyCode = c.Currency.Code,   
                IsSeller = c.SellerOrLandlordId == userId,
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

        var items = rows.Select(x => new GetMySalesQueryDto
        {
            Id = x.Id,
            Status = x.Status,
            Price = x.Amount,
            CurrencyCode = x.CurrencyCode,
            AgreementDate = x.StartDate,
            TransactionDate = x.CompletedOn,
            CreatedAtUtc = x.CreatedAtUtc,
            IsSeller = x.IsSeller,
            OtherPartyName = x.OtherName,
            Property = x.Property
        }).ToList();

        return new PageResult<GetMySalesQueryDto>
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