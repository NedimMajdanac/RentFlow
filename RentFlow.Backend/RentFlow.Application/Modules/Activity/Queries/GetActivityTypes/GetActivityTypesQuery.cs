using MediatR;

namespace RentFlow.Application.Modules.Activity.Queries.GetActivityTypes;

public sealed record GetActivityTypesQuery : IRequest<List<ActivityTypeDto>>;

public sealed class ActivityTypeDto
{
    public required string Value { get; init; }   // the name of the type, as the filter sends it
    public required string Label { get; init; }
    public required string Group { get; init; }
}