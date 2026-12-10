using RentFlow.Application.Modules.Contracts.Common;

namespace RentFlow.Application.Modules.Transactions.Common;

public static class InstallmentSchedule
{
    /// <summary>
    /// Due dates of the monthly rent: on the start day and on the same day of every following month
    /// (a month that is too short uses its last day). A started month counts as a whole one.
    /// Dates are always counted from the start, so 31 January gives 28 February and then 31 March.
    /// </summary>
    public static List<DateOnly> DueDates(DateOnly start, DateOnly end)
        => Enumerable.Range(0, ContractTermsRules.Months(start, end))
            .Select(i => start.AddMonths(i))
            .Where(d => d <= end)
            .ToList();
}