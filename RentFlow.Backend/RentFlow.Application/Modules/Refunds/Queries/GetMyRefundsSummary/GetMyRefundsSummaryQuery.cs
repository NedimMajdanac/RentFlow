using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Domain.Entities;
using RentFlow.Domain.Entities.Finance;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Refunds.Queries.GetMyRefundsSummary;

public sealed record GetMyRefundsSummaryQuery : IRequest<GetMyRefundsSummaryQueryDto>;

public sealed class GetMyRefundsSummaryQueryDto
{
    public required int Total { get; init; }
    public required int Pending { get; init; }
    public required int Completed { get; init; }
    public required int Failed { get; init; }
    public required List<CurrencyTotalDto> Issued { get; init; }     // returned by me (completed), per currency
    public required List<CurrencyTotalDto> Received { get; init; }   // returned to me (completed), per currency
}