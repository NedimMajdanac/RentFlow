using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Admin.Common;

namespace RentFlow.Application.Modules.Admin.Listings.Queries.GetAdminListings;

public sealed class GetAdminListingsQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<GetAdminListingsQuery, PageResult<GetAdminListingsQueryDto>>
{
    public async Task<PageResult<GetAdminListingsQueryDto>> Handle(GetAdminListingsQuery request, CancellationToken ct)
    {
        if (!currentUser.IsAdmin) throw Problems.NotFound("Stranica nije pronađena.");

        var listings = ctx.Listings.AsNoTracking().Where(l => !l.IsDeleted);
        if (request.Status is { } status) listings = listings.Where(l => l.Status == status);

        var total = await listings.CountAsync(ct);

        var rows = await listings
            .OrderByDescending(l => l.CreatedAtUtc).ThenByDescending(l => l.Id)
            .Skip(AdminPaging.Skip(request.PageNumber, request.PageSize))
            .Take(request.PageSize)
            .Select(l => new
            {
                l.Id,
                l.Title,
                l.ListingType,
                l.Status,
                l.Price,
                l.CreatedAtUtc,
                CurrencyCode = l.Currency.Code,   
                l.Property.PropertyType,
                CityName = l.Property.City.Name,
                OwnerId = l.Property.OwnerId,
                OwnerFirst = l.Property.Owner.Firstname,
                OwnerLast = l.Property.Owner.Lastname
            })
            .ToListAsync(ct);

        return new PageResult<GetAdminListingsQueryDto>
        {
            Items = rows.Select(l => new GetAdminListingsQueryDto
            {
                Id = l.Id,
                Title = l.Title,
                ListingType = l.ListingType,
                Status = l.Status,
                Price = l.Price,
                CurrencyCode = l.CurrencyCode,
                PropertyType = l.PropertyType,
                CityName = l.CityName,
                OwnerId = l.OwnerId,
                OwnerName = AdminUserRules.FullName(l.OwnerFirst, l.OwnerLast),
                CreatedAtUtc = l.CreatedAtUtc,
                CanUnpublish = AdminListingRules.CanUnpublish(l.Status),
                CanClose = AdminListingRules.CanClose(l.Status)
            }).ToList(),
            PageSize = request.PageSize,
            CurrentPage = request.PageNumber,
            IncludedTotal = true,
            TotalItems = total,
            TotalPages = (int)Math.Ceiling(total / (double)request.PageSize)
        };
    }
}