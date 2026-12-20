namespace RentFlow.Application.Abstractions;

public sealed record SupportedCurrency(int Id, string Code, string? Name, bool IsBase);

public sealed record ConversionResult(
    int FromCurrencyId, string FromCode, decimal FromAmount, decimal FromRateToBase,
    int ToCurrencyId, string ToCode, decimal ToAmount, decimal ToRateToBase,
    decimal Rate, string BaseCode, int? ExchangeRateId, DateTime? RateValidFromUtc, int RuleVersion)
{
    public bool SameCurrency => FromCurrencyId == ToCurrencyId;
}

public interface ICurrencyConverter
{
    /// <summary>
    /// Converts an amount using the rate that was valid at the end of the given day (the rate history).
    /// Problems are reported as validation errors on the fields "currencyId" (source) and "paidCurrencyId" (target).
    /// </summary>
    Task<ConversionResult> ConvertAsync(
        decimal amount, int fromCurrencyId, int toCurrencyId, DateOnly date, CancellationToken ct,
        string fromField = "currencyId", string toField = "paidCurrencyId");

    /// <summary>The configured currencies that exist in the database, ordered by code.</summary>
    Task<IReadOnlyList<SupportedCurrency>> GetSupportedAsync(CancellationToken ct);

    /// <summary>Throws a validation error (400) when the currency does not exist or is not supported.</summary>
    Task EnsureSupportedAsync(int currencyId, string field, CancellationToken ct);
}