using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Contracts.Commands.ChangeContractStatus;
using RentFlow.Application.Modules.Contracts.Commands.CreateContract;
using RentFlow.Application.Modules.Contracts.Commands.UpdateContract;
using RentFlow.Application.Modules.Contracts.Common;
using RentFlow.Application.Modules.Contracts.Queries.GetContractById;
using RentFlow.Application.Modules.Contracts.Queries.GetContractPdf;
using RentFlow.Application.Modules.Contracts.Queries.GetMyContracts;
using RentFlow.Application.Modules.Contracts.Queries.GetMyContractsSummary;
using RentFlow.Domain.Enums;

namespace RentFlow.WebApi.Controllers;

[ApiController]
[Route("api/contracts")]
[Authorize]
public sealed class ContractsController(ISender mediator) : ControllerBase
{
    [HttpPost("{id:int}/activate")]
    public Task<ChangeContractStatusCommandDto> Activate(int id, CancellationToken ct)
        => mediator.Send(new ChangeContractStatusCommand(id, ContractAction.Activate), ct);

    [HttpPost("{id:int}/complete")]
    public Task<ChangeContractStatusCommandDto> Complete(int id, CancellationToken ct)
        => mediator.Send(new ChangeContractStatusCommand(id, ContractAction.Complete), ct);

    [HttpPost("{id:int}/terminate")]
    public Task<ChangeContractStatusCommandDto> Terminate(int id, CancellationToken ct)
        => mediator.Send(new ChangeContractStatusCommand(id, ContractAction.Terminate), ct);

    [HttpPost]
    public async Task<ActionResult<CreateContractCommandDto>> Create(CreateContractCommand command, CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        return CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    [HttpPut("{id:int}")]
    public async Task<IActionResult> Update(int id, UpdateContractCommand command, CancellationToken ct)
    {
        await mediator.Send(command with { Id = id }, ct);
        return NoContent();
    }

    [HttpGet("my")]
    public Task<PageResult<GetMyContractsQueryDto>> GetMine([FromQuery] GetMyContractsQuery query, CancellationToken ct)
        => mediator.Send(query, ct);

    [HttpGet("my/summary")]
    public Task<GetMyContractsSummaryQueryDto> GetMySummary(
    [FromQuery] int? propertyId, [FromQuery] ContractType? type, CancellationToken ct)
        => mediator.Send(new GetMyContractsSummaryQuery(propertyId, type), ct);

    [HttpGet("{id:int}")]
    public Task<GetContractByIdQueryDto> GetById(int id, CancellationToken ct)
        => mediator.Send(new GetContractByIdQuery(id), ct);

    /// <summary>Downloads the contract (rental or sale) as a PDF. Parties and admins only.</summary>
    [HttpGet("{id:int}/pdf")]
    [Produces("application/pdf")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> GetPdf(int id, CancellationToken ct)
    {
        var file = await mediator.Send(new GetContractPdfQuery(id), ct);
        Response.Headers.CacheControl = "no-store";  
        return File(file.Content, file.ContentType, file.FileName);
    }
}