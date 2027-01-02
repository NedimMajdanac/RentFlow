using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Modules.Activity.Common;
using RentFlow.Domain.Entities;
using RentFlow.Domain.Entities.Identity;

namespace RentFlow.Infrastructure.Common;

/// <summary>
/// Writes activities with a database context of its own. The action has already succeeded and was saved, so a problem here
/// can not touch it, and the recording is not cancelled together with the request of a person who has closed the browser.
/// </summary>
public sealed class ActivityLogger(IServiceScopeFactory scopes, TimeProvider time, ILogger<ActivityLogger> log) : IActivityLogger
{
    private static readonly TimeSpan Timeout = TimeSpan.FromSeconds(5);

    public async Task LogAsync(ActivityRecord record)
    {
        try
        {
            using var cts = new CancellationTokenSource(Timeout);
            await using var scope = scopes.CreateAsyncScope();
            var ctx = scope.ServiceProvider.GetRequiredService<IAppDbContext>();

            ctx.UserActivities.Add(new UserActivityEntity
            {
                UserId = record.UserId,
                ActorIsAdmin = record.ActorIsAdmin,
                Type = record.Type,
                Description = ActivityRules.Truncate(record.Description),
                EntityType = record.EntityType,
                EntityId = record.EntityId,
                OccurredAtUtc = time.GetUtcNow().UtcDateTime
            });

            await ctx.SaveChangesAsync(cts.Token);
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "The activity {Type} of user {UserId} could not be recorded.", record.Type, record.UserId);
        }
    }

    public async Task<(int Id, bool IsAdmin)?> FindUserAsync(string email)
    {
        try
        {
            using var cts = new CancellationTokenSource(Timeout);
            await using var scope = scopes.CreateAsyncScope();
            var ctx = scope.ServiceProvider.GetRequiredService<IAppDbContext>();

            var normalized = email.Trim().ToLower();
            var user = await ctx.Users.AsNoTracking()   
                .Where(u => !u.IsDeleted && u.Email.ToLower() == normalized)
                .Select(u => new { u.Id, u.IsAdmin })
                .FirstOrDefaultAsync(cts.Token);

            return user is null ? null : (user.Id, user.IsAdmin);
        }
        catch (Exception ex)
        {
            log.LogWarning(ex, "The user of a login or registration could not be found for the activity log.");
            return null;
        }
    }
}