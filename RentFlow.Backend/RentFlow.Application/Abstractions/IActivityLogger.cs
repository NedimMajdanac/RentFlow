using RentFlow.Domain.Enums;

namespace RentFlow.Application.Abstractions;

public sealed record ActivityRecord(
    int UserId, bool ActorIsAdmin, ActivityType Type, string Description, ActivityEntityType? EntityType, int? EntityId);

public interface IActivityLogger
{
    /// <summary>Records one activity. It never throws: a failure is written to the application log, and the action stays done.</summary>
    Task LogAsync(ActivityRecord record);

    /// <summary>Finds the user of a command that has no signed-in user yet (login, registration) by their email.</summary>
    Task<(int Id, bool IsAdmin)?> FindUserAsync(string email);
}