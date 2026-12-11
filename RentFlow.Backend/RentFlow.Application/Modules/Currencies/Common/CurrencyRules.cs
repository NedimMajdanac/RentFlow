namespace RentFlow.Application.Modules.Currencies.Common;

/// <summary>
/// The single place where the money rules are defined (see docs/valute-i-zaokruzivanje.md).
/// </summary>
public static class CurrencyRules
{
    /// <summary>Money amounts have two decimals (cents / fenings).</summary>
    public const int AmountDecimals = 2;

    /// <summary>Exchange rates are stored with six decimals (decimal(18,6)).</summary>
    public const int RateDecimals = 6;

    /// <summary>Commercial rounding: 0.125 becomes 0.13 and -0.125 becomes -0.13 (not banker's rounding).</summary>
    public const MidpointRounding Rounding = MidpointRounding.AwayFromZero;

    public static decimal RoundAmount(decimal value) => decimal.Round(value, AmountDecimals, Rounding);

    public static decimal RoundRate(decimal value) => decimal.Round(value, RateDecimals, Rounding);

    /// <summary>
    /// Exclusive upper bound for the rates that apply to a day: a rate that became valid at any moment of that
    /// day (ValidFrom &lt; next day 00:00) is already in force for a payment made on that day.
    /// </summary>
    public static DateTime RateCutoff(DateOnly date)
        => date == DateOnly.MaxValue ? DateTime.MaxValue : date.AddDays(1).ToDateTime(TimeOnly.MinValue);

    public static bool IsSupported(string code, IEnumerable<string> supported)
        => supported.Contains(code, StringComparer.OrdinalIgnoreCase);

    /// <summary>Returns a message when the currency configuration is unusable, otherwise null.</summary>
    public static string? ValidateOptions(string? baseCurrency, IReadOnlyCollection<string>? supported)
    {
        if (supported is null || supported.Count == 0)
            return "Currencies:Supported must contain at least one currency code.";
        if (supported.Any(c => !IsCode(c)))
            return "Currency codes must have exactly three letters (for example BAM).";
        if (supported.Select(c => c.ToUpperInvariant()).Distinct().Count() != supported.Count)
            return "Currencies:Supported contains the same currency twice.";
        if (!IsCode(baseCurrency))
            return "Currencies:BaseCurrency must be a three-letter code.";
        if (!IsSupported(baseCurrency!, supported))
            return "Currencies:BaseCurrency must be one of the supported currencies.";

        return null;

        static bool IsCode(string? code) => code is { Length: 3 } && code.All(char.IsLetter);
    }
    
    /// <summary>
    /// Version of the rounding rules below (2 decimals, half away from zero, one rounding at the end).
    /// It is stored with every conversion, so old transactions can still be recalculated if the rules ever change.
    /// </summary>
    public const int RuleVersion = 1;
}