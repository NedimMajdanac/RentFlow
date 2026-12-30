using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Admin.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Admin.Requests.Queries.GetAdminRequests;

public sealed class GetAdminRequestsQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<GetAdminRequestsQuery, PageResult<GetAdminRequestsQueryDto>>
{
    public async Task<PageResult<GetAdminRequestsQueryDto>> Handle(GetAdminRequestsQuery request, CancellationToken ct)
    {
        if (!currentUser.IsAdmin) throw Problems.NotFound("Stranica nije pronađena.");
        var isAdmin = currentUser.IsAdmin;

        var requests = ctx.Requests.AsNoTracking().Where(r => !r.IsDeleted);
        if (request.Status is { } status) requests = requests.Where(r => r.Status == status);

        var total = await requests.CountAsync(ct);

        var rows = await requests
            .OrderByDescending(r => r.CreatedAtUtc).ThenByDescending(r => r.Id)
            .Skip(AdminPaging.Skip(request.PageNumber, request.PageSize))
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
                ListingId = r.ListingId,
                ListingTitle = r.Listing.Title,
                ListingType = r.Listing.ListingType,
                ListingStatus = r.Listing.Status,
                RequesterId = r.RequesterId,
                RequesterFirst = r.Requester.Firstname,
                RequesterLast = r.Requester.Lastname,
                OwnerId = r.Listing.Property.OwnerId,
                OwnerFirst = r.Listing.Property.Owner.Firstname,
                OwnerLast = r.Listing.Property.Owner.Lastname,
                LiveContract = ctx.Contracts
                    .Where(c => c.RequestId == r.Id && !c.IsDeleted
                             && (c.Status == ContractStatus.Draft || c.Status == ContractStatus.Active))
                    .Select(c => (ContractStatus?)c.Status)
                    .FirstOrDefault()
            })
            .ToListAsync(ct);

        return new PageResult<GetAdminRequestsQueryDto>
        {
            Items = rows.Select(r => new GetAdminRequestsQueryDto
            {
                Id = r.Id,
                Status = r.Status,
                ListingType = r.ListingType,
                Message = r.Message,
                DesiredStartDate = r.DesiredStartDate,
                DesiredEndDate = r.DesiredEndDate,
                CreatedAtUtc = r.CreatedAtUtc,
                RespondedAtUtc = r.RespondedAtUtc,
                ResponseNote = r.ResponseNote,
                ListingId = r.ListingId,
                ListingTitle = r.ListingTitle,
                ListingStatus = r.ListingStatus,
                RequesterId = r.RequesterId,
                RequesterName = AdminUserRules.FullName(r.RequesterFirst, r.RequesterLast),
                OwnerId = r.OwnerId,
                OwnerName = AdminUserRules.FullName(r.OwnerFirst, r.OwnerLast),
                CanReject = AdminRequestRules.CanReject(r.Status, r.RequesterId, isAdmin),
                CanCancel = AdminRequestRules.CanCancel(r.Status, r.ListingStatus, r.LiveContract)
            }).ToList(),
            PageSize = request.PageSize,
            CurrentPage = request.PageNumber,
            IncludedTotal = true,
            TotalItems = total,
            TotalPages = (int)Math.Ceiling(total / (double)request.PageSize)

        };
    }
}