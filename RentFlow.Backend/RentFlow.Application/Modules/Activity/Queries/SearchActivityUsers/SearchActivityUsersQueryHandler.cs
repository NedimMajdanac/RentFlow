using RentFlow.Application.Modules.Admin.Common;
using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Application.Modules.Activity.Queries.SearchActivityUsers
{
    public sealed class SearchActivityUsersQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<SearchActivityUsersQuery, List<ActivityUserDto>>
    {
        private const int MaxResults = 10;

        public async Task<List<ActivityUserDto>> Handle(SearchActivityUsersQuery request, CancellationToken ct)
        {
            if (!currentUser.IsAdmin) throw Problems.NotFound("Stranica nije pronađena.");

            var term = request.Search.Trim();
            var isId = int.TryParse(term, out var id);

            var rows = await ctx.Users.AsNoTracking()   
                .Where(u => !u.IsDeleted
                            && ((u.Firstname + " " + u.Lastname).Contains(term) || u.Email.Contains(term) || (isId && u.Id == id)))
                .OrderBy(u => u.Firstname).ThenBy(u => u.Lastname).ThenBy(u => u.Id)
                .Take(MaxResults)
                .Select(u => new { u.Id, u.Firstname, u.Lastname, u.Email })
                .ToListAsync(ct);

            return rows.Select(u => new ActivityUserDto
            {
                Id = u.Id,
                FullName = AdminUserRules.FullName(u.Firstname, u.Lastname),
                Email = u.Email
            }).ToList();
        }
    }
}
