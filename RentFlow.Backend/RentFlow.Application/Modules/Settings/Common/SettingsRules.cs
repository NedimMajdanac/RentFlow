using RentFlow.Domain.Entities;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Settings.Common;

public static class SettingsRules
{
    public const int MinLength = 8;
    public const int MaxLength = 128;

    /// <summary>
    /// Pure validation of a password change; returns (field, message) pairs, empty when valid.
    /// TODO(starter): make these rules the same as the ones of the registration, so a person is never told two things.
    /// </summary>
    public static List<(string Field, string Message)> Validate(string? current, string? newPassword, string? confirm)
    {
        var errors = new List<(string, string)>();

        if (string.IsNullOrEmpty(current)) errors.Add(("CurrentPassword", "Unesite trenutnu lozinku."));

        if (string.IsNullOrEmpty(newPassword)) errors.Add(("NewPassword", "Unesite novu lozinku."));
        else if (newPassword.Length < MinLength) errors.Add(("NewPassword", $"Lozinka mora imati najmanje {MinLength} znakova."));
        else if (newPassword.Length > MaxLength) errors.Add(("NewPassword", $"Lozinka može imati najviše {MaxLength} znakova."));
        else if (!newPassword.Any(char.IsLetter)) errors.Add(("NewPassword", "Lozinka mora sadržavati slovo."));
        else if (!newPassword.Any(char.IsDigit)) errors.Add(("NewPassword", "Lozinka mora sadržavati cifru."));
        else if (!string.IsNullOrEmpty(current) && newPassword == current)
            errors.Add(("NewPassword", "Nova lozinka mora biti različita od trenutne."));

        if (confirm != newPassword) errors.Add(("ConfirmPassword", "Lozinke se ne podudaraju."));

        return errors;
    }
}

public sealed class PreferencesDto
{
    public required int? PreferredCurrencyId { get; init; }
    public required ListViewMode ListView { get; init; }
}

public static class PreferenceMapper
{
    public const ListViewMode DefaultListView = ListViewMode.Cards;

    /// <summary>
    /// The preferences of a user, with the defaults when nothing was saved. A currency that is not supported any more
    /// counts as no choice (the base currency is used), so the screens never get a currency they can not offer.
    /// </summary>
    public static PreferencesDto ToDto(UserSettingsEntity? settings, IReadOnlyCollection<int> supportedCurrencyIds) => new()
    {
        PreferredCurrencyId = settings?.PreferredCurrencyId is { } id && supportedCurrencyIds.Contains(id) ? id : null,
        ListView = settings?.ListView ?? DefaultListView
    };
}