using FluentValidation;
using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Settings.Common;
using RentFlow.Domain.Entities;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Settings.Commands.UpdatePreferences;

public sealed record UpdatePreferencesCommand : IRequest<PreferencesDto>
{
    /// <summary>A supported currency, or null for "the base currency".</summary>
    public int? PreferredCurrencyId { get; init; }
    public ListViewMode ListView { get; init; }
}

public sealed class UpdatePreferencesCommandValidator : AbstractValidator<UpdatePreferencesCommand>
{
    public UpdatePreferencesCommandValidator()
    {
        RuleFor(x => x.PreferredCurrencyId).GreaterThan(0).When(x => x.PreferredCurrencyId.HasValue);
        RuleFor(x => x.ListView).IsInEnum();
    }
}