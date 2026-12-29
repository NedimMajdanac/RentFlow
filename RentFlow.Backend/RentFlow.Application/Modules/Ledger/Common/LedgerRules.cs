using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Ledger.Common;

public sealed record CurrencyFlow(string CurrencyCode, decimal Incoming, decimal Outgoing);

public static class LedgerRules
{
    public const int MaxPageSize = 50;

    /// <summary>
    /// The page is built from the first (skip + take) rows of each source, so the window has a limit.
    /// A narrower filter is the way to see older entries.
    /// </summary>
    public const int MaxWindow = 2000;

    public static readonly string WindowMessage = $"Pregled je ograničen na prvih {MaxWindow} stavki. Suzite filtere.";

    public static string? ValidateWindow(int pageNumber, int pageSize)
        => (long)pageNumber * pageSize > MaxWindow ? WindowMessage : null;

    public static string? ValidateRange(DateOnly? from, DateOnly? to)
        => from is { } f && to is { } t && t < f ? "Krajnji datum ne može biti prije početnog." : null;

    public static LedgerStatus ToLedgerStatus(TransactionStatus s) => s switch
    {
        TransactionStatus.Pending => LedgerStatus.Pending,
        TransactionStatus.Completed => LedgerStatus.Completed,
        TransactionStatus.Failed => LedgerStatus.Failed,
        _ => throw new ArgumentOutOfRangeException(nameof(s))
    };

    public static LedgerStatus ToLedgerStatus(RefundStatus s) => s switch
    {
        RefundStatus.Pending => LedgerStatus.Pending,
        RefundStatus.Completed => LedgerStatus.Completed,
        RefundStatus.Failed => LedgerStatus.Failed,
        _ => throw new ArgumentOutOfRangeException(nameof(s))
    };

    public static TransactionStatus ToTransactionStatus(LedgerStatus s) => s switch
    {
        LedgerStatus.Pending => TransactionStatus.Pending,
        LedgerStatus.Completed => TransactionStatus.Completed,
        LedgerStatus.Failed => TransactionStatus.Failed,
        _ => throw new ArgumentOutOfRangeException(nameof(s))
    };

    public static RefundStatus ToRefundStatus(LedgerStatus s) => s switch
    {
        LedgerStatus.Pending => RefundStatus.Pending,
        LedgerStatus.Completed => RefundStatus.Completed,
        LedgerStatus.Failed => RefundStatus.Failed,
        _ => throw new ArgumentOutOfRangeException(nameof(s))
    };

    /// <summary>
    /// Which way the money moved for the person looking: a payment moves from the payer to the receiver, a refund
    /// the other way. A person who is neither of the two (an admin looking at all records) gets None.
    /// </summary>
    public static LedgerDirection DirectionOf(LedgerKind kind, bool isReceiver, bool isPayer)
    {
        if (isReceiver == isPayer) return LedgerDirection.None;
        return kind == LedgerKind.Payment
            ? (isReceiver ? LedgerDirection.Incoming : LedgerDirection.Outgoing)
            : (isReceiver ? LedgerDirection.Outgoing : LedgerDirection.Incoming);
    }

    /// <summary>The ascending order: date, then the time of entry, then payment before refund, then id.</summary>
    public static int Compare(LedgerRow a, LedgerRow b)
    {
        var c = a.Date.CompareTo(b.Date);
        if (c != 0) return c;

        c = a.CreatedAtUtc.CompareTo(b.CreatedAtUtc);
        if (c != 0) return c;

        c = a.Kind.CompareTo(b.Kind);
        return c != 0 ? c : a.Id.CompareTo(b.Id);
    }

    /// <summary>
    /// One page of the two sources put together. Each source must already be ordered the same way and contain at
    /// least its first (skip + take) rows: then the page is exactly the page of the complete merged list.
    /// </summary>
    public static List<LedgerRow> MergePage(
        IEnumerable<LedgerRow> payments, IEnumerable<LedgerRow> refunds, int skip, int take, LedgerOrder order)
    {
        var all = payments.Concat(refunds).ToList();

        Comparison<LedgerRow> comparison = order == LedgerOrder.Oldest ? Compare : (a, b) => Compare(b, a);
        all.Sort(comparison);

        return all.Skip(skip).Take(take).ToList();
    }

    /// <summary>Puts the money flows of the payments and of the refunds together, per currency (never across currencies).</summary>
    public static List<LedgerCurrencyTotalDto> MergeTotals(IEnumerable<CurrencyFlow> payments, IEnumerable<CurrencyFlow> refunds)
        => payments.Concat(refunds)
            .GroupBy(f => f.CurrencyCode, StringComparer.Ordinal)
            .Select(g => new LedgerCurrencyTotalDto
            {
                CurrencyCode = g.Key,
                Incoming = g.Sum(f => f.Incoming),
                Outgoing = g.Sum(f => f.Outgoing),
                Net = g.Sum(f => f.Incoming) - g.Sum(f => f.Outgoing)
            })
            .OrderBy(t => t.CurrencyCode, StringComparer.Ordinal)
            .ToList();
}