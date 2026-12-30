using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Admin.Agreements.Queries.GetAdminAgreements;
using RentFlow.Application.Modules.Admin.Listings.Commands.AdminChangeListingStatus;
using RentFlow.Application.Modules.Admin.Listings.Queries.GetAdminListings;
using RentFlow.Application.Modules.Admin.Requests.Commands.AdminChangeRequestStatus;
using RentFlow.Application.Modules.Admin.Requests.Queries.GetAdminRequests;
using RentFlow.Application.Modules.Admin.Users.Queries.GetUsers;
using RentFlow.Application.Modules.Listings.Common;
using RentFlow.Application.Modules.Requests.Commands.ChangeRequestStatus;
using RentFlow.Application.Modules.Requests.Common;

namespace RentFlow.WebApi.Controllers;

[ApiController]
[Route("api/admin")]
[Authorize(Policy = AuthPolicies.AdminOnly)]
public sealed class AdminController(ISender mediator) : ControllerBase
{
    [HttpGet("access-check")]
    public IActionResult AccessCheck() => Ok(new { message = "Admin pristup potvrđen." });

    /// <summary>One page of the users of the application. Admins only.</summary>
    [HttpGet("users")]
    public Task<PageResult<GetUsersQueryDto>> Get([FromQuery] GetUsersQuery query, CancellationToken ct)
        => mediator.Send(query, ct);

    /// <summary>Listings of every owner with their statuses, filtered by status. Admins only.</summary>
    [HttpGet("listings")]
    public Task<PageResult<GetAdminListingsQueryDto>> Get([FromQuery] GetAdminListingsQuery query, CancellationToken ct)
        => mediator.Send(query, ct);

    /// <summary>Withdraws a listing (it becomes a draft). Pending requests for it are rejected.</summary>
    [HttpPost("listings/{id:int}/unpublish")]
    public Task<AdminListingActionDto> Unpublish(int id, CancellationToken ct)
        => mediator.Send(new AdminChangeListingStatusCommand(id, ListingAction.Unpublish), ct);

    /// <summary>Closes a listing. Pending requests for it are rejected.</summary>
    [HttpPost("listings/{id:int}/close")]
    public Task<AdminListingActionDto> Close(int id, CancellationToken ct)
        => mediator.Send(new AdminChangeListingStatusCommand(id, ListingAction.Close), ct);

    /// <summary>Optional explanation the requester will see.</summary>
    public sealed record RejectBody(string? Note);

    /// <summary>Rental and purchase requests of everybody with their statuses, filtered by status. Admins only.</summary>
    [HttpGet("requests")]
    public Task<PageResult<GetAdminRequestsQueryDto>> Get([FromQuery] GetAdminRequestsQuery query, CancellationToken ct)
        => mediator.Send(query, ct);

    [HttpPost("requests/{id:int}/reject")]
    public Task<ChangeRequestStatusCommandDto> Reject(int id, [FromBody] RejectBody? body, CancellationToken ct)
        => mediator.Send(new AdminChangeRequestStatusCommand(id, RequestAction.Reject, body?.Note), ct);

    [HttpPost("requests/{id:int}/cancel")]
    public Task<ChangeRequestStatusCommandDto> Cancel(int id, CancellationToken ct)
        => mediator.Send(new AdminChangeRequestStatusCommand(id, RequestAction.Cancel), ct);

    /// <summary>Rental agreements and sale records of everybody, filtered by status and date. Admins only.</summary>
    [HttpGet("agreements")]
    public Task<PageResult<GetAdminAgreementsQueryDto>> Get([FromQuery] GetAdminAgreementsQuery query, CancellationToken ct)
        => mediator.Send(query, ct);
}