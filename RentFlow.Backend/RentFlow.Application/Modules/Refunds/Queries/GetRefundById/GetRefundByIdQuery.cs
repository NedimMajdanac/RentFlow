using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Refunds.Common;
using RentFlow.Application.Modules.Transactions.Common;

namespace RentFlow.Application.Modules.Refunds.Queries.GetRefundById;

public sealed record GetRefundByIdQuery(int Id) : IRequest<RefundDetailsDto>;

public sealed class RefundDetailsDto
{
    public required RefundItemDto Refund { get; init; }
    public required string Formula { get; init; }
    public required List<string> Steps { get; init; }
    public required bool Verified { get; init; }
    public required List<string> Problems { get; init; }
}