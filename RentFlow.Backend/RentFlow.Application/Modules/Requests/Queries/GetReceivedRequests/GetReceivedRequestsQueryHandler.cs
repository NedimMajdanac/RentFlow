using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Requests.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Requests.Queries.GetReceivedRequests;

public sealed class GetReceivedRequestsQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<GetReceivedRequestsQuery, PageResult<GetReceivedRequestsQueryDto>>
{
    public async Task<PageResult<GetReceivedRequestsQueryDto>> Handle(GetReceivedRequestsQuery request, CancellationToken ct)
    {
        var query = ctx.Requests.AsNoTracking()
            .Where(r => !r.IsDeleted && r.Listing.Property.OwnerId == currentUser.UserId);

        if (request.Status is { } status) query = query.Where(r => r.Status == status);
        if (request.ListingType is { } type) query = query.Where(r => r.Listing.ListingType == type);
        if (request.PropertyId is { } propertyId) query = query.Where(r => r.Listing.PropertyId == propertyId);
        if (request.ListingId is { } listingId) query = query.Where(r => r.ListingId == listingId);

        var total = await query.CountAsync(ct);

        var rows = await query
            .OrderBy(r => r.Status == RequestStatus.Pending ? 0 : 1)
            .ThenByDescending(r => r.CreatedAtUtc).ThenByDescending(r => r.Id)
            .Skip((request.PageNumber - 1) * request.PageSize)
            .Take(request.PageSize)
            .Select(r => new
            {
                r.Id,
                r.Status,
                r.Message,
                r.DesiredStartDate,
                r.DesiredEndDate,
                r.CreatedAtUtc,
                r.RespondedAtUtc,
                r.ResponseNote,
                LiveContractId = ctx.Contracts
                    .Where(c => c.RequestId == r.Id && !c.IsDeleted
                             && (c.Status == ContractStatus.Draft || c.Status == ContractStatus.Active))
                    .Select(c => (int?)c.Id)
                    .FirstOrDefault(),
                Requester = new RequestPartyDto
                {
                    Id = r.Requester.Id,
                    Name = r.Requester.Firstname + " " + r.Requester.Lastname,
                    IsVerified = r.Requester.IsVerified,
                    ProfileImageUrl = r.Requester.ProfileImageUrl,
                    MemberSinceUtc = r.Requester.CreatedAtUtc
                },
                Listing = new RequestListingDto
                {
                    Id = r.Listing.Id,
                    PropertyId = r.Listing.PropertyId,
                    Title = r.Listing.Title,
                    ListingType = r.Listing.ListingType,
                    Status = r.Listing.Status,
                    Price = r.Listing.Price,
                    CurrencyCode = r.Listing.Currency.Code,   
                    PropertyType = r.Listing.Property.PropertyType,
                    CityName = r.Listing.Property.City.Name,
                    MainImageUrl = r.Listing.Property.Images
                        .Where(i => !i.IsDeleted)
                        .OrderByDescending(i => i.IsMain).ThenBy(i => i.SortOrder)
                        .Select(i => i.Url).FirstOrDefault()
                }
            })
            .ToListAsync(ct);

        var items = rows.Select(x => new GetReceivedRequestsQueryDto
        {
            Id = x.Id,
            Status = x.Status,
            Message = x.Message,
            DesiredStartDate = x.DesiredStartDate,
            DesiredEndDate = x.DesiredEndDate,
            CreatedAtUtc = x.CreatedAtUtc,
            RespondedAtUtc = x.RespondedAtUtc,
            ResponseNote = x.ResponseNote,
            CanRespond = x.Status == RequestStatus.Pending && x.Listing.Status == ListingStatus.Active,
            ContractId = x.LiveContractId,
            Requester = x.Requester,
            Listing = x.Listing
        }).ToList();

        return new PageResult<GetReceivedRequestsQueryDto>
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