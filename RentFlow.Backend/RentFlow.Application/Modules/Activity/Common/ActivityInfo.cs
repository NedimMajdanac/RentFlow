using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Activity.Common;

/// <summary>What the catalog says about one successful command.</summary>
/// <param name="ActorEmail">Only for commands without a signed-in user (login, registration): the person is found by email.</param>
public sealed record ActivityInfo(
    ActivityType Type, string Description,
    ActivityEntityType? EntityType = null, int? EntityId = null, string? ActorEmail = null);