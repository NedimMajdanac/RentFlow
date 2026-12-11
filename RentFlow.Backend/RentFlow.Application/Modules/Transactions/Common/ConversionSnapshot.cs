using RentFlow.Application.Abstractions;

namespace RentFlow.Application.Modules.Transactions.Common;

/// <summary>
/// Everything needed to explain and recheck a conversion, without looking at the current rate list.
/// Mirrors the snapshot columns of the transaction.
/// </summary>
public sealed record ConversionSnapshot(
    string BaseCurrencyCode,
    string OriginalCurrencyCode, decimal OriginalAmount, decimal OriginalRateToBase,
    string PaidCurrencyCode, decimal PaidAmount, decimal PaidRateToBase,
    decimal AppliedRate, DateOnly RateDate, int? ExchangeRateId, DateTime? RateValidFromUtc, int RuleVersion)
{
    public bool SameCurrency => string.Equals(OriginalCurrencyCode, PaidCurrencyCode, StringComparison.OrdinalIgnoreCase);

    public static ConversionSnapshot From(ConversionResult q, DateOnly rateDate) => new(
        q.BaseCode, q.FromCode, q.FromAmount, q.FromRateToBase, q.ToCode, q.ToAmount, q.ToRateToBase,
        q.Rate, rateDate, q.ExchangeRateId, q.RateValidFromUtc, q.RuleVersion);
}