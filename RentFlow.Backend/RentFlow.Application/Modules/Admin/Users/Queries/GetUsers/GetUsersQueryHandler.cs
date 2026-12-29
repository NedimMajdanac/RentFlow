using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Admin.Common;

namespace RentFlow.Application.Modules.Admin.Users.Queries.GetUsers;

public sealed class GetUsersQueryHandler(IAppDbContext ctx, IAppCurrentUser currentUser)
    : IRequestHandler<GetUsersQuery, PageResult<GetUsersQueryDto>>
{
    public async Task<PageResult<GetUsersQueryDto>> Handle(GetUsersQuery request, CancellationToken ct)
    {
        if (!currentUser.IsAdmin) throw Problems.NotFound("Stranica nije pronađena.");

        var users = ctx.Users.AsNoTracking().Where(u => !u.IsDeleted);   

        var total = await users.CountAsync(ct);

        var rows = await users
            .OrderByDescending(u => u.CreatedAtUtc).ThenByDescending(u => u.Id)
            .Skip(AdminUserRules.Skip(request.PageNumber, request.PageSize))
            .Take(request.PageSize)
            .Select(u => new
            {
                u.Id,
                u.Firstname,
                u.Lastname,
                u.Email,
                u.City,
                u.IsAdmin,
                u.IsEnabled,
                u.IsVerified,
                u.ProfileImageUrl,
                u.CreatedAtUtc
            })   
            .ToListAsync(ct);

        return new PageResult<GetUsersQueryDto>
        {
            Items = rows.Select(u => new GetUsersQueryDto
            {
                Id = u.Id,
                FullName = AdminUserRules.FullName(u.Firstname, u.Lastname),
                Email = u.Email,
                City = AdminUserRules.CityOrNull(u.City),
                IsAdmin = u.IsAdmin,
                IsEnabled = u.IsEnabled,
                IsVerified = u.IsVerified,
                ProfileImageUrl = u.ProfileImageUrl,
                CreatedAtUtc = u.CreatedAtUtc
            }).ToList(),
            PageSize = request.PageSize,
            CurrentPage = request.PageNumber,
            IncludedTotal = true,
            TotalItems = total,
            TotalPages = (int)Math.Ceiling(total / (double)request.PageSize)
        };
    }
}