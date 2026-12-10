using RentFlow.Application.Modules.Currencies.Common;

namespace RentFlow.Application.Modules.Transactions.Common;

/// <summary>Currency arithmetic. The rules themselves (decimals, rounding mode) live in <see cref="CurrencyRules"/>.</summary>
public static class MoneyMath
{
    public static decimal Round(decimal value) => CurrencyRules.RoundAmount(value);

    /// <summary>
    /// Converts through the base currency: every rate says how many units of the base currency one unit of the
    /// currency is worth, and the base currency itself has the rate 1. The rates are used with full precision and
    /// the result is rounded once, at the very end.
    /// </summary>
    public static decimal Convert(decimal amount, decimal fromRateToBase, decimal toRateToBase)
    {
        Guard(fromRateToBase, toRateToBase);
        return CurrencyRules.RoundAmount(amount * fromRateToBase / toRateToBase);
    }

    /// <summary>The rate stored with a transaction: how many units of the target currency one unit of the source is worth.</summary>
    public static decimal CrossRate(decimal fromRateToBase, decimal toRateToBase)
    {
        Guard(fromRateToBase, toRateToBase);
        return CurrencyRules.RoundRate(fromRateToBase / toRateToBase);
    }

    private static void Guard(decimal from, decimal to)
    {
        if (from <= 0 || to <= 0) throw new ArgumentOutOfRangeException(nameof(from), "Exchange rates must be positive.");
    }
}