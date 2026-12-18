using RentFlow.Application.Modules.Contracts.Documents;
using RentFlow.Application.Modules.Currencies.Common;

namespace RentFlow.Application.Modules.Transactions.Common;

public static class ConversionVerifier
{
    /// <summary>
    /// Recalculates the conversion from the stored snapshot alone and compares it with what was stored.
    /// Returns the problems found (empty = consistent). The current rate list is never consulted, so a later
    /// change of the rates can not make an old payment look wrong.
    /// </summary>
    public static List<string> Check(ConversionSnapshot s)
    {
        if (s.RuleVersion != CurrencyRules.RuleVersion)
            return [$"Nepoznata verzija pravila zaokruživanja ({s.RuleVersion}): preračun se ne može provjeriti."];

        var problems = new List<string>();

        if (s.OriginalAmount <= 0 || s.PaidAmount <= 0) problems.Add("Iznosi moraju biti veći od nule.");

        if (s.OriginalRateToBase <= 0 || s.PaidRateToBase <= 0)
        {
            problems.Add("Kursevi moraju biti veći od nule.");
            return problems;   
        }

        if (IsBase(s, s.OriginalCurrencyCode) && s.OriginalRateToBase != 1m)
            problems.Add("Kurs osnovne valute (valuta ugovora) mora biti 1.");
        if (IsBase(s, s.PaidCurrencyCode) && s.PaidRateToBase != 1m)
            problems.Add("Kurs osnovne valute (plaćena valuta) mora biti 1.");

        if (s.SameCurrency)
        {
            if (s.PaidAmount != s.OriginalAmount) problems.Add("Valute su iste, a plaćeni iznos se razlikuje od iznosa ugovora.");
            if (s.AppliedRate != 1m) problems.Add("Valute su iste, a kurs nije 1.");
            if (s.OriginalRateToBase != s.PaidRateToBase) problems.Add("Valute su iste, a kursevi se razlikuju.");
            if (s.ExchangeRateId is not null || s.RateValidFromUtc is not null)
                problems.Add("Valute su iste, a uz uplatu je sačuvan podatak o kursu.");
            return problems;
        }

        if (s.ExchangeRateId is null || s.RateValidFromUtc is null)
            problems.Add("Nedostaje podatak o korištenom kursu.");
        else if (s.RateValidFromUtc >= CurrencyRules.RateCutoff(s.RateDate))
            problems.Add("Sačuvani kurs nije važio na dan uplate.");

        var recalculated = MoneyMath.Convert(s.OriginalAmount, s.OriginalRateToBase, s.PaidRateToBase);
        if (recalculated != s.PaidAmount)
            problems.Add($"Plaćeni iznos ({ContractTexts.Money(s.PaidAmount, s.PaidCurrencyCode)}) ne odgovara preračunu " +
                         $"iz sačuvanih kurseva ({ContractTexts.Money(recalculated, s.PaidCurrencyCode)}).");

        var cross = MoneyMath.CrossRate(s.OriginalRateToBase, s.PaidRateToBase);
        if (cross != s.AppliedRate)
            problems.Add($"Primijenjeni kurs ({ContractTexts.Rate(s.AppliedRate)}) ne odgovara kursevima prema osnovnoj valuti ({ContractTexts.Rate(cross)}).");

        return problems;
    }

    /// <summary>The amount recalculated from the snapshot; null when the rates are not usable.</summary>
    public static decimal? Recalculate(ConversionSnapshot s)
    {
        if (s.OriginalRateToBase <= 0 || s.PaidRateToBase <= 0) return null;
        return s.SameCurrency ? s.OriginalAmount : MoneyMath.Convert(s.OriginalAmount, s.OriginalRateToBase, s.PaidRateToBase);
    }

    private static bool IsBase(ConversionSnapshot s, string code)
        => string.Equals(code, s.BaseCurrencyCode, StringComparison.OrdinalIgnoreCase);
}