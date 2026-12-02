using RentFlow.Application.Modules.Requests.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Contracts.Common;

public sealed class ContractPropertyDto
{
    public required int PropertyId { get; init; }
    public required int ListingId { get; init; }
    public required string Title { get; init; }
    public required string Address { get; init; }
    public required string CityName { get; init; }
    public required PropertyType PropertyType { get; init; }
    public required string? MainImageUrl { get; init; }
}