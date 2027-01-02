using System;
using System.Collections.Generic;
using System.Text;
using MediatR;
using Microsoft.Extensions.Logging;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Modules.Activity.Common;
using RentFlow.Domain.Enums;


namespace RentFlow.Application.Common.Behaviors
{
    
    /// <summary>
    /// Records the important actions of the users. It runs after the command has succeeded, and only for the commands in
    /// <see cref="ActivityCatalog"/>. Nothing in here can fail the request: the action has already happened.
    /// </summary>
    public sealed class ActivityLoggingBehavior<TRequest, TResponse>(
        IAppCurrentUser currentUser, IActivityLogger activity, ILogger<ActivityLoggingBehavior<TRequest, TResponse>> log)
        : IPipelineBehavior<TRequest, TResponse> where TRequest : notnull
    {
        public async Task<TResponse> Handle(TRequest request, RequestHandlerDelegate<TResponse> next, CancellationToken ct)
        {
            // an exception of the command (validation, rules, conflicts) leaves here: what failed is not recorded
            var response = await next();

            var resolve = ActivityCatalog.Find(typeof(TRequest));
            if (resolve is null) return response;   // queries and every command that is not recorded

            try
            {
                if (resolve(request, response) is { } info) await RecordAsync(info);
            }
            catch (Exception ex)
            {
                log.LogWarning(ex, "The activity of {Request} could not be recorded.", typeof(TRequest).Name);
            }

            return response;
        }

        private async Task RecordAsync(ActivityInfo info)
        {
            int userId;
            bool isAdmin;

            if (info.ActorEmail is { } email)
            {
                // login and registration: nobody is signed in yet, so the person is found by email
                if (await activity.FindUserAsync(email) is not { } actor) return;
                (userId, isAdmin) = actor;
            }
            else
            {
                userId = currentUser.UserId ?? throw new UnauthorizedException("Korisnik nije prijavljen.");
                isAdmin = currentUser.IsAdmin;
            }

            // an activity that is about the person (login, registration, password) points to their own record
            var entityId = info.EntityId ?? (info.EntityType == ActivityEntityType.User ? userId : null);

            await activity.LogAsync(new ActivityRecord(userId, isAdmin, info.Type, info.Description, info.EntityType, entityId));
        }
    }
}
