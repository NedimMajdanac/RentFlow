namespace RentFlow.Application.Modules.Transactions.Common;

public static class MoneyMath
{
    public static decimal Round(decimal value) => decimal.Round(value, 2, MidpointRounding.AwayFromZero);

    /// <summary>
    /// Converts through the base currency (KM): every rate says how many KM one unit of the currency is worth.
    /// The base currency itself has the rate 1.
    /// </summary>
    public static decimal Convert(decimal amount, decimal fromRateToBam, decimal toRateToBam)
    {
        Guard(fromRateToBam, toRateToBam);
        return Round(amount * fromRateToBam / toRateToBam);
    }

    /// <summary>The rate stored with a transaction: how many units of the paid currency one unit of the original is worth.</summary>
    public static decimal CrossRate(decimal fromRateToBam, decimal toRateToBam)
    {
        Guard(fromRateToBam, toRateToBam);
        return decimal.Round(fromRateToBam / toRateToBam, 6, MidpointRounding.AwayFromZero);
    }

    private static void Guard(decimal from, decimal to)
    {
        if (from <= 0 || to <= 0) throw new ArgumentOutOfRangeException(nameof(from), "Exchange rates must be positive.");
    }
}