using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Contracts.Common;
using RentFlow.Application.Modules.Properties.Common;
using RentFlow.Application.Modules.Requests.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Contracts.Queries.GetContractById;

public sealed record GetContractByIdQuery(int Id) : IRequest<GetContractByIdQueryDto>;

public sealed class GetContractByIdQueryDto
{
    public required int Id { get; init; }
    public required int RequestId { get; init; }
    public required ContractType ContractType { get; init; }
    public required ContractStatus Status { get; init; }
    public required DateOnly StartDate { get; init; }
    public required DateOnly? EndDate { get; init; }
    public required int? DurationDays { get; init; }
    public required int? DurationMonths { get; init; }
    public required decimal Amount { get; init; }
    public required int CurrencyId { get; init; }
    public required string CurrencyCode { get; init; }
    public required decimal? Deposit { get; init; }
    public required DateTime CreatedAtUtc { get; init; }

    public required bool IsLandlord { get; init; }
    public required bool IsTenant { get; init; }

    public required bool CanEdit { get; init; }
    public required bool CanActivate { get; init; }
    public required bool CanTerminate { get; init; }
    public required bool CanComplete { get; init; }

    public required ContractPropertyDto Property { get; init; }
    public required RequestPartyDto Landlord { get; init; }
    public required RequestPartyDto Tenant { get; init; }
    public required string DocumentNumber { get; init; }
}

