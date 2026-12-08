using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Contracts.Documents;
using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Transactions.Queries.GetContractPayments;

public sealed record GetContractPaymentsQuery(int ContractId) : IRequest<ContractPaymentsDto>;

public sealed class ContractPaymentsDto
{
    public required int ContractId { get; init; }
    public required ContractType ContractType { get; init; }
    public required ContractStatus ContractStatus { get; init; }
    public required string DocumentNumber { get; init; }
    public required string CurrencyCode { get; init; }
    public required bool IsReceiver { get; init; }
    public required bool IsPayer { get; init; }

    /// <summary>The kinds of payment that can be recorded right now (the form offers only these).</summary>
    public required List<TransactionPurpose> AllowedPurposes { get; init; }

    public required PaymentSummaryDto Summary { get; init; }
    public required List<InstallmentDto> Installments { get; init; }
    public required List<TransactionItemDto> Transactions { get; init; }
}