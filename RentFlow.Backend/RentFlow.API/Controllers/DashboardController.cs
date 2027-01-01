using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentFlow.Application.Modules.Dashboard.Common;
using RentFlow.Application.Modules.Dashboard.Queries.GetDashboard;

namespace RentFlow.WebApi.Controllers;

[ApiController]
[Route("api/dashboard")]
[Authorize]
public sealed class DashboardController(ISender mediator) : ControllerBase
{
    /// <summary>The dashboard of the signed-in person: their properties, requests, agreements and money. Nobody else's.</summary>
    [HttpGet]
    public Task<DashboardDto> Get(CancellationToken ct) => mediator.Send(new GetDashboardQuery(), ct);
}