namespace RentFlow.Application.Modules.Contracts.Common;

public static class ContractTermsRules
{
    public const int MinRentalDays = 7;
    public const int MaxRentalDays = 3650;   
    public const decimal MaxAmount = 100_000_000m;
    public const int MaxDepositMonths = 12;

   
    public static List<(string Field, string Message)> Validate(
        DateOnly start, DateOnly end, decimal amount, decimal? deposit, DateOnly today)
    {
        var errors = new List<(string, string)>();

        if (start < today)
            errors.Add(("StartDate", "Početak najma ne može biti u prošlosti."));

        if (end <= start)
            errors.Add(("EndDate", "Kraj najma mora biti poslije početka."));
        else
        {
            var days = end.DayNumber - start.DayNumber;
            if (days < MinRentalDays) errors.Add(("EndDate", $"Najam mora trajati najmanje {MinRentalDays} dana."));
            if (days > MaxRentalDays) errors.Add(("EndDate", "Najam može trajati najviše 10 godina."));
        }

        if (amount <= 0) errors.Add(("Amount", "Najamnina mora biti veća od nule."));
        else if (amount > MaxAmount) errors.Add(("Amount", "Najamnina je prevelika."));
        else if (decimal.Round(amount, 2) != amount) errors.Add(("Amount", "Najviše dvije decimale."));

        if (deposit is { } d)
        {
            if (d < 0) errors.Add(("Deposit", "Depozit ne može biti negativan."));
            else if (decimal.Round(d, 2) != d) errors.Add(("Deposit", "Najviše dvije decimale."));
            else if (amount > 0 && d > amount * MaxDepositMonths)
                errors.Add(("Deposit", $"Depozit ne može biti veći od {MaxDepositMonths} najamnina."));
        }

        return errors;
    }

    public static int Months(DateOnly start, DateOnly end)
    {
        var months = (end.Year - start.Year) * 12 + end.Month - start.Month;
        if (end.Day > start.Day) months++;
        return Math.Max(1, months);
    }
}