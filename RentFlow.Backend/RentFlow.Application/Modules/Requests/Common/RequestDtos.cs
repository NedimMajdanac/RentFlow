using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Requests.Common;

/// <summary>The part of a listing that a request screen needs.</summary>
public sealed class RequestListingDto
{
    public required int Id { get; init; }
    public required int PropertyId { get; init; }
    public required string Title { get; init; }
    public required ListingType ListingType { get; init; }
    public required ListingStatus Status { get; init; }
    public required decimal Price { get; init; }
    public required string CurrencyCode { get; init; }
    public required PropertyType PropertyType { get; init; }
    public required string CityName { get; init; }
    public required string? MainImageUrl { get; init; }
}

/// <summary>Public data about a person in a request.</summary>
public sealed class RequestPartyDto
{
    public required int Id { get; init; }
    public required string Name { get; init; }
    public required bool IsVerified { get; init; }
    public required string? ProfileImageUrl { get; init; }
    public required DateTime MemberSinceUtc { get; init; }

    /// <summary>Phone and email. Filled in only after the request has been accepted, and only for the two parties.</summary>
    public RequestContactDto? Contact { get; init; }
}

public sealed class RequestContactDto
{
    public required string? Phone { get; init; }
    public required string Email { get; init; }
}