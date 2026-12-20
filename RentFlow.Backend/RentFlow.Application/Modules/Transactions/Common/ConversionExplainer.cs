using RentFlow.Application.Modules.Contracts.Documents;

namespace RentFlow.Application.Modules.Transactions.Common;

public static class ConversionExplainer
{
    /// <summary>"900,00 KM × 1,00 ÷ 1,95583 = 460,16 EUR"</summary>
    public static string Formula(ConversionSnapshot s) => s.SameCurrency
        ? $"{ContractTexts.Money(s.OriginalAmount, s.OriginalCurrencyCode)} (bez preračuna)"
        : $"{ContractTexts.Money(s.OriginalAmount, s.OriginalCurrencyCode)} × {ContractTexts.Rate(s.OriginalRateToBase)} " +
          $"÷ {ContractTexts.Rate(s.PaidRateToBase)} = {ContractTexts.Money(s.PaidAmount, s.PaidCurrencyCode)}";

    /// <summary>The conversion in plain steps. Built only from the stored snapshot.</summary>
    public static List<string> Steps(ConversionSnapshot s, string dayLabel = "uplate")
    {
        var steps = new List<string>
        {
            $"Osnovna valuta je {s.BaseCurrencyCode}. Kurs valute kaže koliko osnovne valute vrijedi jedna jedinica te valute."
        };

        if (s.SameCurrency)
        {
            steps.Add($"Valuta ugovora i valuta plaćanja su iste ({s.OriginalCurrencyCode}), pa preračun nije potreban.");
            return steps;
        }

        if (!IsBase(s, s.OriginalCurrencyCode))
            steps.Add($"1 {s.OriginalCurrencyCode} = {ContractTexts.Rate(s.OriginalRateToBase)} {s.BaseCurrencyCode}");
        if (!IsBase(s, s.PaidCurrencyCode))
            steps.Add($"1 {s.PaidCurrencyCode} = {ContractTexts.Rate(s.PaidRateToBase)} {s.BaseCurrencyCode}");

        steps.Add(s.RateValidFromUtc is { } from
        ? $"Korišten je kurs koji je važio na dan {dayLabel} ({ContractTexts.Date(s.RateDate)}), na snazi od {ContractTexts.Date(DateOnly.FromDateTime(from))}."
        : $"Korišten je kurs koji je važio na dan {dayLabel} ({ContractTexts.Date(s.RateDate)}).");

        steps.Add($"Račun: {Formula(s)}");
        steps.Add($"Primijenjeni kurs: 1 {s.OriginalCurrencyCode} = {ContractTexts.Rate(s.AppliedRate)} {s.PaidCurrencyCode}");
        steps.Add("Rezultat je zaokružen na dvije decimale (komercijalno), jednom, na kraju računa.");
        return steps;
    }

    private static bool IsBase(ConversionSnapshot s, string code)
        => string.Equals(code, s.BaseCurrencyCode, StringComparison.OrdinalIgnoreCase);
}