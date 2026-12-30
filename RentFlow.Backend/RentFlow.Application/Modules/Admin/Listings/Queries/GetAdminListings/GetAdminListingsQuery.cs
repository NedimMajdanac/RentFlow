using FluentValidation;
using MediatR;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Admin.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Admin.Listings.Queries.GetAdminListings;

public sealed record GetAdminListingsQuery : IRequest<PageResult<GetAdminListingsQueryDto>>
{
    public ListingStatus? Status { get; init; }
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

public sealed class GetAdminListingsQueryDto
{
    public required int Id { get; init; }
    public required string Title { get; init; }
    public required ListingType ListingType { get; init; }
    public required ListingStatus Status { get; init; }
    public required decimal Price { get; init; }
    public required string CurrencyCode { get; init; }
    public required PropertyType PropertyType { get; init; }
    public required string CityName { get; init; }
    public required int OwnerId { get; init; }
    public required string OwnerName { get; init; }
    public required DateTime CreatedAtUtc { get; init; }

    /// <summary>What the administrator can still do, from the same rules the actions use.</summary>
    public required bool CanUnpublish { get; init; }
    public required bool CanClose { get; init; }
}

public sealed class GetAdminListingsQueryValidator : AbstractValidator<GetAdminListingsQuery>
{
    public GetAdminListingsQueryValidator()
    {
        RuleFor(x => x.Status).IsInEnum().When(x => x.Status.HasValue);
        RuleFor(x => x.PageNumber).InclusiveBetween(1, AdminPaging.MaxPageNumber);
        RuleFor(x => x.PageSize).InclusiveBetween(1, AdminPaging.MaxPageSize);
    }
}