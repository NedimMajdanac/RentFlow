namespace RentFlow.Application.Modules.Sales.Common;

public static class SaleTermsRules
{
    public const decimal MaxPrice = 100_000_000m;

    /// <summary>
    /// A user may record the sale a day or so after it happened, but the date cannot be in the future.
    /// One day of tolerance covers users whose local date is ahead of the server's UTC date.
    /// </summary>
    public const int FutureToleranceDays = 1;

    /// <summary>
    /// Pure validation of the agreed price: positive, within the limit, two decimals at most. When the listing
    /// is not negotiable the price and currency must match the listing exactly.
    /// </summary>
    public static List<(string Field, string Message)> ValidatePrice(
        decimal price, int currencyId, decimal listingPrice, int listingCurrencyId, bool negotiable)
    {
        var errors = new List<(string, string)>();

        if (price <= 0) errors.Add(("Price", "Cijena mora biti veća od nule."));
        else if (price > MaxPrice) errors.Add(("Price", "Cijena je prevelika."));
        else if (decimal.Round(price, 2) != price) errors.Add(("Price", "Najviše dvije decimale."));
        else if (!negotiable && (price != listingPrice || currencyId != listingCurrencyId))
            errors.Add(("Price", "Cijena u oglasu nije po dogovoru, pa dogovorena cijena mora biti ista kao u oglasu."));

        return errors;
    }

    /// <summary>The transaction cannot be in the future or earlier than the purchase request it came from.</summary>
    public static List<(string Field, string Message)> ValidateTransactionDate(
        DateOnly date, DateOnly requestedOn, DateOnly today)
    {
        var errors = new List<(string, string)>();

        if (date > today.AddDays(FutureToleranceDays))
            errors.Add(("TransactionDate", "Datum transakcije ne može biti u budućnosti."));
        else if (date < requestedOn)
            errors.Add(("TransactionDate", "Datum transakcije ne može biti prije slanja zahtjeva za kupovinu."));

        return errors;
    }
}