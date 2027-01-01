using MediatR;
using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common;
using RentFlow.Application.Modules.Currencies.Common;
using RentFlow.Application.Modules.Settings.Common;

namespace RentFlow.Application.Modules.Settings.Queries.GetSettings;

public sealed record GetSettingsQuery : IRequest<SettingsDto>;

public sealed class SettingsDto
{
    public required AccountDto Account { get; init; }
    public required PreferencesDto Preferences { get; init; }
    public required ApplicationInfoDto Application { get; init; }
}

/// <summary>What the settings page shows about the account. Contact data stays on the profile.</summary>
public sealed class AccountDto
{
    public required int Id { get; init; }
    public required string FullName { get; init; }
    public required string Email { get; init; }
    public required bool IsAdmin { get; init; }
    public required bool IsVerified { get; init; }
    public required DateTime MemberSinceUtc { get; init; }
}

public sealed class ApplicationInfoDto
{
    public required string BaseCurrencyCode { get; init; }
    public required int AmountDecimals { get; init; }
    public required List<AppCurrencyDto> Currencies { get; init; }
}

public sealed class AppCurrencyDto
{
    public required int Id { get; init; }
    public required string Code { get; init; }
    public required string? Name { get; init; }
    public required bool IsBase { get; init; }

    /// <summary>How many units of the base currency one unit is worth today; null when there is no rate for today.</summary>
    public required decimal? RateToBase { get; init; }
    public required DateTime? RateValidFromUtc { get; init; }
}