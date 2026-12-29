using FluentValidation;
using MediatR;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Admin.Common;

namespace RentFlow.Application.Modules.Admin.Users.Queries.GetUsers;

public sealed record GetUsersQuery : IRequest<PageResult<GetUsersQueryDto>>
{
    public int PageNumber { get; init; } = 1;
    public int PageSize { get; init; } = 10;
}

/// <summary>What an administrator sees of a user in the list. No password, token version, phone or address.</summary>
public sealed class GetUsersQueryDto
{
    public required int Id { get; init; }
    public required string FullName { get; init; }
    public required string Email { get; init; }
    public required string? City { get; init; }
    public required bool IsAdmin { get; init; }
    public required bool IsEnabled { get; init; }
    public required bool IsVerified { get; init; }
    public required string? ProfileImageUrl { get; init; }
    public required DateTime CreatedAtUtc { get; init; }
}

public sealed class GetUsersQueryValidator : AbstractValidator<GetUsersQuery>
{
    public GetUsersQueryValidator()
    {
        RuleFor(x => x.PageNumber).InclusiveBetween(1, AdminUserRules.MaxPageNumber);
        RuleFor(x => x.PageSize).InclusiveBetween(1, AdminUserRules.MaxPageSize);
    }
}