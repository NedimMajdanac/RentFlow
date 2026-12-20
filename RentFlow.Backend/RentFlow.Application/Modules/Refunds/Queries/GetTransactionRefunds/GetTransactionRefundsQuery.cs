using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Refunds.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Refunds.Queries.GetTransactionRefunds;

public sealed record GetTransactionRefundsQuery(int TransactionId) : IRequest<TransactionRefundsDto>;

public sealed class TransactionRefundsDto
{
    public required int TransactionId { get; init; }
    public required int ContractId { get; init; }
    public required TransactionStatus PaymentStatus { get; init; }   // the original payment stays in the history
    public required decimal PaymentAmount { get; init; }             // what was paid, in the payment currency
    public required string PaymentCurrencyCode { get; init; }
    public required decimal Refunded { get; init; }                  // completed refunds, in the payment currency
    public required decimal Pending { get; init; }                   // reserved by pending refunds
    public required decimal Refundable { get; init; }                // what can still be refunded
    public required bool CanRefund { get; init; }
    public required string? CannotRefundReason { get; init; }
    public required List<RefundItemDto> Refunds { get; init; }
}