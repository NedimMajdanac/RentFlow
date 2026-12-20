using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Refunds.Commands.RecordRefund;
using RentFlow.Application.Modules.Refunds.Commands.ResolveRefund;
using RentFlow.Application.Modules.Refunds.Common;
using RentFlow.Application.Modules.Refunds.Queries.GetMyRefunds;
using RentFlow.Application.Modules.Refunds.Queries.GetMyRefundsSummary;
using RentFlow.Application.Modules.Refunds.Queries.GetRefundById;
using RentFlow.Application.Modules.Refunds.Queries.GetRefundQuote;
using RentFlow.Application.Modules.Transactions.Common;

namespace RentFlow.API.Controllers;

[ApiController]
[Route("api/refunds")]
[Authorize]
public sealed class RefundsController(ISender mediator) : ControllerBase
{
    /// <summary>Optional explanation the returning side leaves with a decision.</summary>
    public sealed record RefundDecisionBody(string? Note);

    [HttpPost]
    public async Task<IActionResult> Record(RecordRefundCommand command, CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        // a repeat of a request that already succeeded answers 200 with the same refund
        return result.AlreadyRecorded ? Ok(result) : CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPost("{id:int}/confirm")]
    public Task<ResolveRefundCommandDto> Confirm(int id, [FromBody] RefundDecisionBody? body, CancellationToken ct)
        => mediator.Send(new ResolveRefundCommand(id, TransactionAction.Confirm, body?.Note), ct);

    [HttpPost("{id:int}/fail")]
    public Task<ResolveRefundCommandDto> Fail(int id, [FromBody] RefundDecisionBody? body, CancellationToken ct)
        => mediator.Send(new ResolveRefundCommand(id, TransactionAction.Fail, body?.Note), ct);

    [HttpGet("my")]
    public Task<PageResult<RefundItemDto>> GetMine([FromQuery] GetMyRefundsQuery query, CancellationToken ct)
        => mediator.Send(query, ct);

    [HttpGet("my/summary")]
    public Task<GetMyRefundsSummaryQueryDto> GetMySummary(CancellationToken ct)
        => mediator.Send(new GetMyRefundsSummaryQuery(), ct);

    [HttpGet("{id:int}")]
    public Task<RefundDetailsDto> GetById(int id, CancellationToken ct)
        => mediator.Send(new GetRefundByIdQuery(id), ct);

    /// <summary>What a refund in another currency comes to (rate valid on the refund date); nothing is saved.</summary>
    [HttpGet("quote")]
    public Task<RefundQuoteDto> Quote([FromQuery] GetRefundQuoteQuery query, CancellationToken ct)
        => mediator.Send(query, ct);
}