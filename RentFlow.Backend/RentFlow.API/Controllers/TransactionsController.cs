using MediatR;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Refunds.Queries.GetTransactionRefunds;
using RentFlow.Application.Modules.Transactions.Commands.ChangeTransactionCurrency;
using RentFlow.Application.Modules.Transactions.Commands.RecordTransaction;
using RentFlow.Application.Modules.Transactions.Commands.ResolveTransaction;
using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Application.Modules.Transactions.Queries.AuditTransactionConversions;
using RentFlow.Application.Modules.Transactions.Queries.GetContractPayments;
using RentFlow.Application.Modules.Transactions.Queries.GetCurrencyChangePreview;
using RentFlow.Application.Modules.Transactions.Queries.GetMyTransactions;
using RentFlow.Application.Modules.Transactions.Queries.GetMyTransactionsSummary;
using RentFlow.Application.Modules.Transactions.Queries.GetPaymentQuote;
using RentFlow.Application.Modules.Transactions.Queries.GetTransactionById;
using RentFlow.Application.Modules.Transactions.Queries.GetTransactionConversion;

namespace RentFlow.API.Controllers;

[ApiController]
[Route("api/transactions")]
[Authorize]
public sealed class TransactionsController(ISender mediator) : ControllerBase
{
    /// <summary>Optional explanation the receiver leaves with a decision.</summary>
    public sealed record CustomDecisionBody(string? Note, decimal? ExpectedPaidAmount = null, int? ExpectedPaidCurrencyId = null);

    [HttpPost]
    public async Task<IActionResult> Record(RecordTransactionCommand command, CancellationToken ct)
    {
        var result = await mediator.Send(command, ct);
        return result.AlreadyRecorded ? Ok(result) : CreatedAtAction(nameof(GetById), new { id = result.Id }, result);
    }

    /// <summary>Shows what a payment in another currency comes to (rate valid on the payment date), without saving anything.</summary>
    [HttpGet("quote")]
    public Task<PaymentQuoteDto> Quote([FromQuery] GetPaymentQuoteQuery query, CancellationToken ct)
        => mediator.Send(query, ct);


    [HttpPost("{id:int}/fail")]
    public Task<ResolveTransactionCommandDto> Fail(int id, [FromBody] CustomDecisionBody? body, CancellationToken ct)
        => mediator.Send(new ResolveTransactionCommand(id, TransactionAction.Fail, body?.Note), ct);

    [HttpGet("my")]
    public Task<PageResult<TransactionItemDto>> GetMine([FromQuery] GetMyTransactionsQuery query, CancellationToken ct)
        => mediator.Send(query, ct);

    [HttpGet("my/summary")]
    public Task<GetMyTransactionsSummaryQueryDto> GetMySummary(CancellationToken ct)
        => mediator.Send(new GetMyTransactionsSummaryQuery(), ct);

    [HttpGet("contract/{contractId:int}")]
    public Task<ContractPaymentsDto> GetForContract(int contractId, CancellationToken ct)
        => mediator.Send(new GetContractPaymentsQuery(contractId), ct);

    [HttpGet("{id:int}")]
    public Task<TransactionItemDto> GetById(int id, CancellationToken ct)
        => mediator.Send(new GetTransactionByIdQuery(id), ct);

    /// <summary>Explains how the paid amount was calculated, from the data stored with the payment, and checks it.</summary>
    [HttpGet("{id:int}/conversion")]
    public Task<TransactionConversionDto> GetConversion(int id, CancellationToken ct)
        => mediator.Send(new GetTransactionConversionQuery(id), ct);

    /// <summary>Rechecks the stored conversion of every payment. Admins only.</summary>
    [HttpGet("conversion-audit")]
    [Authorize(Policy = AuthPolicies.AdminOnly)]
    public Task<ConversionAuditDto> AuditConversions(CancellationToken ct)
        => mediator.Send(new AuditTransactionConversionsQuery(), ct);

    /// <summary>What was refunded for a payment, what can still be refunded, and every refund with its status.</summary>
    [HttpGet("{id:int}/refunds")]
    public Task<TransactionRefundsDto> GetRefunds(int id, CancellationToken ct)
        => mediator.Send(new GetTransactionRefundsQuery(id), ct);

    [HttpPost("{id:int}/confirm")]
    public Task<ResolveTransactionCommandDto> Confirm(int id, [FromBody] CustomDecisionBody? body, CancellationToken ct)
        => mediator.Send(new ResolveTransactionCommand(
            id, TransactionAction.Confirm, body?.Note, body?.ExpectedPaidAmount, body?.ExpectedPaidCurrencyId), ct);

    /// <summary>Body of the currency change.</summary>
    public sealed record ChangeCurrencyBody(int PaidCurrencyId, decimal? ExpectedPaidAmount, string? Note);

    /// <summary>Shows what a pending payment would become in another currency (rate valid on the payment date). Nothing is saved.</summary>
    [HttpGet("{id:int}/currency-preview")]
    public Task<CurrencyChangePreviewDto> PreviewCurrencyChange(int id, [FromQuery] int paidCurrencyId, CancellationToken ct)
        => mediator.Send(new GetCurrencyChangePreviewQuery { TransactionId = id, PaidCurrencyId = paidCurrencyId }, ct);

    /// <summary>Changes the currency of a pending payment: the amount is recalculated and the change is recorded in the history.</summary>
    [HttpPost("{id:int}/change-currency")]
    public Task<ChangeTransactionCurrencyCommandDto> ChangeCurrency(int id, ChangeCurrencyBody body, CancellationToken ct)
        => mediator.Send(new ChangeTransactionCurrencyCommand
        {
            TransactionId = id,
            PaidCurrencyId = body.PaidCurrencyId,
            ExpectedPaidAmount = body.ExpectedPaidAmount,
            Note = body.Note
        }, ct);
}