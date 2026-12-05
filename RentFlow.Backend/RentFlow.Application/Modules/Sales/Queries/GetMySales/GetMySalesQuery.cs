using FluentValidation;
using MediatR;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Contracts.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Sales.Queries.GetMySales;

/// <summary>Which side of the sale the current user is on.</summary>
public enum SaleRole { Any, Seller, Buyer }

public sealed class GetMySalesQuery : IRequest<PageResult<GetMySalesQueryDto>>
{
    public ContractStatus? Status { get; init; }
    public SaleRole Role { get; init; } = SaleRole.Any;
    public int? PropertyId { get; init; }
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

public sealed class GetMySalesQueryValidator : AbstractValidator<GetMySalesQuery>
{
    public GetMySalesQueryValidator()
    {
        RuleFor(x => x.PageNumber).GreaterThanOrEqualTo(1);
        RuleFor(x => x.PageSize).InclusiveBetween(1, 50);
        RuleFor(x => x.Status).IsInEnum();
        RuleFor(x => x.Role).IsInEnum();
    }
}

public sealed class GetMySalesQueryDto
{
    public required int Id { get; init; }
    public required ContractStatus Status { get; init; }
    public required decimal Price { get; init; }
    public required string CurrencyCode { get; init; }
    public required DateOnly AgreementDate { get; init; }
    public required DateOnly? TransactionDate { get; init; }   // set once the sale is completed
    public required DateTime CreatedAtUtc { get; init; }
    public required bool IsSeller { get; init; }
    public required string OtherPartyName { get; init; }
    public required ContractPropertyDto Property { get; init; }
}