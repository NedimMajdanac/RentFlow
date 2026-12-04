using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Contracts.Queries.GetMyContractsSummary;

public sealed record GetMyContractsSummaryQuery(int? PropertyId = null, ContractType? Type = null) : IRequest<GetMyContractsSummaryQueryDto>;

public sealed class GetMyContractsSummaryQueryDto
{
    public required int Total { get; init; }
    public required int Draft { get; init; }
    public required int Active { get; init; }
    public required int Completed { get; init; }
    public required int Terminated { get; init; }
}