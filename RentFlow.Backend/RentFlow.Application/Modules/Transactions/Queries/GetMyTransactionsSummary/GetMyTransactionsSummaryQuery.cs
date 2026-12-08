using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Transactions.Queries.GetMyTransactionsSummary;

public sealed record GetMyTransactionsSummaryQuery : IRequest<GetMyTransactionsSummaryQueryDto>;

public sealed class GetMyTransactionsSummaryQueryDto
{
    public required int PendingToConfirm { get; init; }     
    public required int PendingAnnounced { get; init; }    
    public required List<CurrencyTotalDto> Received { get; init; }   
    public required List<CurrencyTotalDto> Paid { get; init; }
}