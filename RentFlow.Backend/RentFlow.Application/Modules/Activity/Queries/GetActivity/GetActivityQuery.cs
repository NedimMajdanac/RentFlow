using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Activity.Common;
using RentFlow.Application.Modules.Admin.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Activity.Queries.GetActivity;

public sealed record GetActivityQuery : IRequest<PageResult<ActivityItemDto>>
{
    public int? UserId { get; init; }
    public ActivityType? Type { get; init; }

    /// <summary>Days, both ends included. The days are the person's own days: see OffsetMinutes.</summary>
    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }

    /// <summary>How many minutes the person's clock is ahead of UTC (Bosnia: 60 or 120). The browser knows it; 0 means UTC days.</summary>
    public int OffsetMinutes { get; init; }

    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

public sealed class ActivityItemDto
{
    public required int Id { get; init; }
    public required int UserId { get; init; }
    public required string UserName { get; init; }
    public required bool ActorIsAdmin { get; init; }
    public required ActivityType Type { get; init; }
    public required string TypeLabel { get; init; }
    public required string Group { get; init; }
    public required string Description { get; init; }
    public required ActivityEntityType? EntityType { get; init; }
    public required int? EntityId { get; init; }
    public required DateTime OccurredAtUtc { get; init; }
}

public sealed class GetActivityQueryValidator : AbstractValidator<GetActivityQuery>
{
    public GetActivityQueryValidator()
    {
        RuleFor(x => x.UserId).GreaterThan(0).When(x => x.UserId.HasValue);
        RuleFor(x => x.Type).IsInEnum().When(x => x.Type.HasValue);
        RuleFor(x => x.To)
            .Must((x, _) => ActivityRules.ValidateRange(x.From, x.To) is null)
            .WithMessage("Krajnji datum ne može biti prije početnog.");
        RuleFor(x => x.OffsetMinutes).InclusiveBetween(-ActivityRules.MaxOffsetMinutes, ActivityRules.MaxOffsetMinutes);
        RuleFor(x => x.PageNumber).InclusiveBetween(1, AdminPaging.MaxPageNumber);
        RuleFor(x => x.PageSize).InclusiveBetween(1, AdminPaging.MaxPageSize);
    }
}