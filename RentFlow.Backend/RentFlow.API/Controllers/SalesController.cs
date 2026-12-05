using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Sales.Commands.CompleteSale;
using RentFlow.Application.Modules.Sales.Commands.CreateSale;
using RentFlow.Application.Modules.Sales.Commands.UpdateSale;
using RentFlow.Application.Modules.Sales.Queries.GetMySales;
using RentFlow.Application.Modules.Sales.Queries.GetSaleById;

namespace RentFlow.API.Controllers;

[ApiController]
[Route("api/sales")]
[Authorize]
public sealed class SalesController(ISender mediator) : ControllerBase
{
    [HttpPost]
    public async Task<ActionResult<CreateSaleCommandDto>> Create(CreateSaleCommand command, CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateSaleCommand command, CancellationToken ct)
    {
        await mediator.Send(command with { Id = id }, ct);
        return NoContent();
    }

    [HttpPost("{id:int}/complete")]
    public Task<CompleteSaleCommandDto> Complete(int id, CompleteSaleCommand command, CancellationToken ct)
        => mediator.Send(command with { Id = id }, ct);

    [HttpGet("my")]
    public Task<PageResult<GetMySalesQueryDto>> GetMine([FromQuery] GetMySalesQuery query, CancellationToken ct)
        => mediator.Send(query, ct);

    [HttpGet("{id:int}")]
    public Task<GetSaleByIdQueryDto> GetById(int id, CancellationToken ct)
        => mediator.Send(new GetSaleByIdQuery(id), ct);
}