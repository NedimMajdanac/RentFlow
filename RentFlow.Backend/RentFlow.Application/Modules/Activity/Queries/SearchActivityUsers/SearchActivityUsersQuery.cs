using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Activity.Common;
using RentFlow.Application.Modules.Admin.Common;

namespace RentFlow.Application.Modules.Activity.Queries.SearchActivityUsers;

public sealed record SearchActivityUsersQuery(string Search) : IRequest<List<ActivityUserDto>>;

public sealed class ActivityUserDto
{
    public required int Id { get; init; }
    public required string FullName { get; init; }
    public required string Email { get; init; }
}

public sealed class SearchActivityUsersQueryValidator : AbstractValidator<SearchActivityUsersQuery>
{
    public SearchActivityUsersQueryValidator()
    {
        RuleFor(x => x.Search)
            .Must(s => s is not null && s.Trim().Length >= ActivityRules.MinSearchLength)
            .WithMessage($"Unesite najmanje {ActivityRules.MinSearchLength} znaka.")
            .MaximumLength(ActivityRules.MaxSearchLength);
    }
}