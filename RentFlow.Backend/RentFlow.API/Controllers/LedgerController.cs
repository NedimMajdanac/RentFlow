using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Ledger.Common;
using RentFlow.Application.Modules.Ledger.Queries.GetLedger;
using RentFlow.Application.Modules.Ledger.Queries.GetLedgerSummary;

namespace RentFlow.API.Controllers;


[ApiController]
[Route("api/ledger")]
[Authorize]
public sealed class LedgerController(ISender mediator) : ControllerBase
{

    [HttpGet]
    public Task<PageResult<LedgerEntryDto>> GetMine([FromQuery] GetLedgerQuery query, CancellationToken ct)
        => mediator.Send(query with { AllRecords = false }, ct);

    [HttpGet("summary")]
    public Task<LedgerSummaryDto> GetMineSummary([FromQuery] GetLedgerSummaryQuery query, CancellationToken ct)
        => mediator.Send(query with { AllRecords = false }, ct);


    [HttpGet("all")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public Task<PageResult<LedgerEntryDto>> GetAll([FromQuery] GetLedgerQuery query, CancellationToken ct)
        => mediator.Send(query with { AllRecords = true }, ct);

    [HttpGet("all/summary")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public Task<LedgerSummaryDto> GetAllSummary([FromQuery] GetLedgerSummaryQuery query, CancellationToken ct)
        => mediator.Send(query with { AllRecords = true }, ct);
}