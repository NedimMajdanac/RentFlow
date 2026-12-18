using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Transactions.Common;

namespace RentFlow.Application.Modules.Transactions.Queries.AuditTransactionConversions;

public sealed record AuditTransactionConversionsQuery : IRequest<ConversionAuditDto>;

public sealed class ConversionAuditDto
{
    public required int Checked { get; init; }
    public required int Inconsistent { get; init; }
    public required bool Truncated { get; init; }               
    public required List<ConversionAuditItemDto> Items { get; init; }
}

public sealed class ConversionAuditItemDto
{
    public required int TransactionId { get; init; }
    public required int ContractId { get; init; }
    public required List<string> Problems { get; init; }
}