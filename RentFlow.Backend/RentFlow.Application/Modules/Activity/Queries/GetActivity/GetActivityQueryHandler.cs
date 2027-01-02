using RentFlow.Application.Modules.Activity.Common;
using RentFlow.Application.Modules.Admin.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Activity.Queries.GetActivity
{
    public sealed class GetActivityQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<GetActivityQuery, PageResult<ActivityItemDto>>
    {
        public async Task<PageResult<ActivityItemDto>> Handle(GetActivityQuery request, CancellationToken ct)
        {
            if (!currentUser.IsAdmin) throw Problems.NotFound("Stranica nije pronađena.");

            var activities = ctx.UserActivities.AsNoTracking().Where(a => !a.IsDeleted);

            if (request.UserId is { } userId) activities = activities.Where(a => a.UserId == userId);
            if (request.Type is { } type) activities = activities.Where(a => a.Type == type);

            var (fromUtc, toUtc) = ActivityRules.DayRange(request.From, request.To, request.OffsetMinutes);
            if (fromUtc is { } from) activities = activities.Where(a => a.OccurredAtUtc >= from);
            if (toUtc is { } to) activities = activities.Where(a => a.OccurredAtUtc < to);

            var total = await activities.CountAsync(ct);

            var rows = await activities
                .OrderByDescending(a => a.OccurredAtUtc).ThenByDescending(a => a.Id)
                .Skip(AdminPaging.Skip(request.PageNumber, request.PageSize))
                .Take(request.PageSize)
                .Select(a => new
                {
                    a.Id,
                    a.UserId,
                    First = a.User.Firstname,
                    Last = a.User.Lastname,
                    a.ActorIsAdmin,
                    a.Type,
                    a.Description,
                    a.EntityType,
                    a.EntityId,
                    a.OccurredAtUtc
                })
                .ToListAsync(ct);

            return new PageResult<ActivityItemDto>
            {
                Items = rows.Select(a => new ActivityItemDto
                {
                    Id = a.Id,
                    UserId = a.UserId,
                    UserName = AdminUserRules.FullName(a.First, a.Last),
                    ActorIsAdmin = a.ActorIsAdmin,
                    Type = a.Type,
                    TypeLabel = ActivityTypes.LabelOf(a.Type),
                    Group = ActivityTypes.GroupOf(a.Type),
                    Description = a.Description,
                    EntityType = a.EntityType,
                    EntityId = a.EntityId,
                    OccurredAtUtc = a.OccurredAtUtc
                }).ToList(),
                PageSize = request.PageSize,
                CurrentPage = request.PageNumber,
                IncludedTotal = true,
                TotalItems = total,
                TotalPages = (int)Math.Ceiling(total / (double)request.PageSize)
            };
        }
    }
}
