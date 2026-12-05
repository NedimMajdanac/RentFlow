using FluentValidation;
using MediatR;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Contracts.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Contracts.Queries.GetMyContracts;

/// <summary>Which side of the contract the current user is on.</summary>
public enum ContractRole { Any, Landlord, Tenant }

public sealed class GetMyContractsQuery : IRequest<PageResult<GetMyContractsQueryDto>>
{
    public ContractStatus? Status { get; init; }
    public ContractRole Role { get; init; } = ContractRole.Any;
    public int? PropertyId { get; init; }   
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 10;
    public ContractType? Type { get; init; }
}

public sealed class GetMyContractsQueryValidator : AbstractValidator<GetMyContractsQuery>
{
    public GetMyContractsQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 50);
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Role).IsInEnum();
    }
}

public sealed class GetMyContractsQueryDto
{
    public required int Id { get; init; }
    public required ContractType ContractType { get; init; }
    public required ContractStatus Status { get; init; }
    public required DateOnly StartDate { get; init; }
    public required DateOnly? EndDate { get; init; }
    public required decimal Amount { get; init; }
    public required string CurrencyCode { get; init; }
    public required decimal? Deposit { get; init; }
    public required DateTime CreatedAtUtc { get; init; }

    public required bool IsLandlord { get; init; }   
    public required string OtherPartyName { get; init; }
    public required ContractPropertyDto Property { get; init; }
}