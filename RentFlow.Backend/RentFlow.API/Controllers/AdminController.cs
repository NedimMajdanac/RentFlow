using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Admin.Users.Queries.GetUsers;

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
}