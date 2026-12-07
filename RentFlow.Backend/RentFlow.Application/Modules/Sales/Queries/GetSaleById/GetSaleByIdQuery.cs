using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Contracts.Common;
using RentFlow.Application.Modules.Properties.Common;
using RentFlow.Application.Modules.Requests.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Sales.Queries.GetSaleById;

public sealed record GetSaleByIdQuery(int Id) : IRequest<GetSaleByIdQueryDto>;

public sealed class GetSaleByIdQueryDto
{
    public required int Id { get; init; }
    public required int RequestId { get; init; }
    public required ContractStatus Status { get; init; }
    public required decimal Price { get; init; }
    public required int CurrencyId { get; init; }
    public required string CurrencyCode { get; init; }
    public required decimal ListingPrice { get; init; }
    public required string ListingCurrencyCode { get; init; }
    public required bool ListingNegotiable { get; init; }
    public required DateOnly AgreementDate { get; init; }
    public required DateOnly? TransactionDate { get; init; }
    public required DateTime CreatedAtUtc { get; init; }

    public required bool IsSeller { get; init; }
    public required bool IsBuyer { get; init; }

    public required bool CanEdit { get; init; }
    public required bool CanActivate { get; init; }
    public required bool CanComplete { get; init; }
    public required bool CanTerminate { get; init; }

    public required ContractPropertyDto Property { get; init; }
    public required RequestPartyDto Seller { get; init; }
    public required RequestPartyDto Buyer { get; init; }
    public required string DocumentNumber { get; init; }
}