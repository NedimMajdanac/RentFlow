using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Dashboard.Common;

public sealed record ListingRow(int PropertyId, ListingStatus Status, DateTime CreatedAtUtc, int Id);

public sealed record InstallmentRow(int Id, int ContractId, string PropertyTitle, DateOnly DueDate, decimal Amount, string CurrencyCode);

public sealed record InstallmentBalance(
    int Id, int ContractId, string PropertyTitle, DateOnly DueDate, decimal Amount, decimal Remaining, string CurrencyCode);

public static class DashboardRules
{
    public const int EndingSoonDays = 30;

    public static DateOnly MonthStart(DateOnly today) => new(today.Year, today.Month, 1);

    /// <summary>
    /// The status of a property is the status of its newest listing that is not closed (the same rule as in the list of
    /// properties); without such a listing the property is free.
    /// </summary>
    public static PropertyStatusCountsDto PropertyCounts(IReadOnlyCollection<int> propertyIds, IEnumerable<ListingRow> listings)
    {
        var current = listings
            .Where(l => l.Status != ListingStatus.Closed)
            .GroupBy(l => l.PropertyId)
            .ToDictionary(g => g.Key, g => g.OrderByDescending(l => l.CreatedAtUtc).ThenByDescending(l => l.Id).First().Status);

        int Of(ListingStatus s) => propertyIds.Count(id => current.TryGetValue(id, out var status) && status == s);

        return new PropertyStatusCountsDto
        {
            Total = propertyIds.Count,
            Free = propertyIds.Count(id => !current.ContainsKey(id)),
            Draft = Of(ListingStatus.Draft),
            Active = Of(ListingStatus.Active),
            Reserved = Of(ListingStatus.Reserved),
            Rented = Of(ListingStatus.Rented),
            Sold = Of(ListingStatus.Sold)
        };
    }

    public static ListingStatusCountsDto ListingCounts(IEnumerable<(ListingStatus Status, int Count)> grouped)
    {
        var rows = grouped.ToList();
        int Of(ListingStatus s) => rows.Where(r => r.Status == s).Sum(r => r.Count);

        return new ListingStatusCountsDto
        {
            Total = rows.Sum(r => r.Count),
            Draft = Of(ListingStatus.Draft),
            Active = Of(ListingStatus.Active),
            Reserved = Of(ListingStatus.Reserved),
            Rented = Of(ListingStatus.Rented),
            Sold = Of(ListingStatus.Sold),
            Closed = Of(ListingStatus.Closed)
        };
    }

    public static RequestStatusCountsDto RequestCounts(IEnumerable<(RequestStatus Status, int Count)> grouped)
    {
        var rows = grouped.ToList();
        int Of(RequestStatus s) => rows.Where(r => r.Status == s).Sum(r => r.Count);

        return new RequestStatusCountsDto
        {
            Total = rows.Sum(r => r.Count),
            Pending = Of(RequestStatus.Pending),
            Accepted = Of(RequestStatus.Accepted),
            Rejected = Of(RequestStatus.Rejected),
            Cancelled = Of(RequestStatus.Cancelled)
        };
    }

    public static int CountOf(IEnumerable<(ContractStatus Status, int Count)> grouped, ContractStatus status)
        => grouped.Where(r => r.Status == status).Sum(r => r.Count);

    /// <summary>A rental that is in progress and ends within the next days (today included).</summary>
    public static bool IsEndingSoon(ContractType type, ContractStatus status, DateOnly? end, DateOnly today, int days = EndingSoonDays)
        => type == ContractType.Rent && status == ContractStatus.Active
           && end is { } e && e >= today && e <= today.AddDays(days);

    public static Dictionary<int, decimal> SumById(IEnumerable<(int Id, decimal Sum)> rows)
        => rows.GroupBy(r => r.Id).ToDictionary(g => g.Key, g => g.Sum(r => r.Sum));

    /// <summary>
    /// What is still open on each installment: its amount minus what was paid (confirmed payments) plus what was
    /// returned (completed refunds), in the currency of the contract. Never negative.
    /// </summary>
    public static List<InstallmentBalance> Balances(
        IEnumerable<InstallmentRow> rows, IReadOnlyDictionary<int, decimal> paid, IReadOnlyDictionary<int, decimal> refunded)
        => rows.Select(r =>
        {
            var net = Math.Max(0m, paid.GetValueOrDefault(r.Id) - refunded.GetValueOrDefault(r.Id));
            return new InstallmentBalance(r.Id, r.ContractId, r.PropertyTitle, r.DueDate, r.Amount,
                PaymentMath.Remaining(r.Amount, net), r.CurrencyCode);
        }).ToList();

    /// <summary>The installments that were due before today and are not covered, with the open amounts per currency.</summary>
    public static DashboardOverdueDto Overdue(IEnumerable<InstallmentBalance> balances, DateOnly today)
    {
        var overdue = balances.Where(b => b.DueDate < today && b.Remaining > 0).ToList();

        return new DashboardOverdueDto
        {
            Count = overdue.Count,
            Amounts = overdue
                .GroupBy(b => b.CurrencyCode, StringComparer.Ordinal)
                .Select(g => new DashboardMoneyDto { CurrencyCode = g.Key, Amount = g.Sum(b => b.Remaining) })
                .OrderBy(m => m.CurrencyCode, StringComparer.Ordinal)
                .ToList()
        };
    }

    /// <summary>The earliest installment that still has something to pay (it can already be overdue).</summary>
    public static DashboardNextDueDto? NextDue(IEnumerable<InstallmentBalance> balances, DateOnly today)
    {
        var next = balances.Where(b => b.Remaining > 0).OrderBy(b => b.DueDate).ThenBy(b => b.Id).FirstOrDefault();
        return next is null
            ? null
            : new DashboardNextDueDto
            {
                ContractId = next.ContractId,
                PropertyTitle = next.PropertyTitle,
                DueDate = next.DueDate,
                Remaining = next.Remaining,
                CurrencyCode = next.CurrencyCode,
                IsOverdue = next.DueDate < today
            };
    }
}