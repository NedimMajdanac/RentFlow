using RentFlow.Application.Modules.Ledger.Common;
using RentFlow.Domain.Enums;
using Xunit;

public class LedgerRulesTest
{
    private static LedgerRow Row(LedgerKind kind, int id, DateOnly date, DateTime? created = null) => new()
    {
        Kind = kind, Id = id, Date = date, CreatedAtUtc = created ?? date.ToDateTime(new TimeOnly(9, 0))
    };

    private static DateOnly D(int day) => new(2027, 3, day);
    private static string Ids(IEnumerable<LedgerRow> rows) => string.Join(" ", rows.Select(r => $"{(r.Kind == LedgerKind.Payment ? 'P' : 'R')}{r.Id}"));

    // ---------- statuses ----------
    [Fact]
    public void Statuses_map_both_ways_without_loss()
    {
        foreach (var s in Enum.GetValues<LedgerStatus>())
        {
            Assert.Equal(s, LedgerRules.ToLedgerStatus(LedgerRules.ToTransactionStatus(s)));
            Assert.Equal(s, LedgerRules.ToLedgerStatus(LedgerRules.ToRefundStatus(s)));
        }
    }

    // ---------- direction ----------
    [Theory]
    [InlineData(LedgerKind.Payment, true, false, LedgerDirection.Incoming)]    // the landlord receives a payment
    [InlineData(LedgerKind.Payment, false, true, LedgerDirection.Outgoing)]    // the tenant makes it
    [InlineData(LedgerKind.Refund, true, false, LedgerDirection.Outgoing)]     // the landlord returns money
    [InlineData(LedgerKind.Refund, false, true, LedgerDirection.Incoming)]     // the tenant gets it back
    [InlineData(LedgerKind.Payment, false, false, LedgerDirection.None)]       // an admin looking at somebody else's record
    [InlineData(LedgerKind.Refund, false, false, LedgerDirection.None)]
    public void Direction_follows_who_pays_and_who_receives(LedgerKind kind, bool receiver, bool payer, LedgerDirection expected)
        => Assert.Equal(expected, LedgerRules.DirectionOf(kind, receiver, payer));

    // ---------- filters ----------
    [Fact]
    public void The_end_of_the_period_cannot_be_before_its_start()
    {
        Assert.NotNull(LedgerRules.ValidateRange(D(10), D(9)));
        Assert.Null(LedgerRules.ValidateRange(D(10), D(10)));
        Assert.Null(LedgerRules.ValidateRange(D(10), null));
        Assert.Null(LedgerRules.ValidateRange(null, D(9)));
        Assert.Null(LedgerRules.ValidateRange(null, null));
    }

    [Theory]
    [InlineData(1, 50, true)]
    [InlineData(40, 50, true)]     // exactly 2000
    [InlineData(41, 50, false)]
    [InlineData(200, 10, true)]
    [InlineData(201, 10, false)]
    [InlineData(int.MaxValue, 50, false)]   // no overflow
    public void The_window_of_the_view_is_limited(int page, int size, bool allowed)
        => Assert.Equal(allowed, LedgerRules.ValidateWindow(page, size) is null);

    // ---------- order and paging ----------
    [Fact]
    public void Newest_first_puts_the_two_sources_in_one_list()
    {
        var payments = new[] { Row(LedgerKind.Payment, 1, D(10)), Row(LedgerKind.Payment, 2, D(8)), Row(LedgerKind.Payment, 3, D(3)) };
        var refunds = new[] { Row(LedgerKind.Refund, 1, D(9)), Row(LedgerKind.Refund, 2, D(1)) };

        Assert.Equal("P1 R1 P2", Ids(LedgerRules.MergePage(payments, refunds, 0, 3, LedgerOrder.Newest)));
        Assert.Equal("P3 R2", Ids(LedgerRules.MergePage(payments, refunds, 3, 3, LedgerOrder.Newest)));
    }

    [Fact]
    public void Oldest_first_is_the_exact_opposite()
    {
        var payments = new[] { Row(LedgerKind.Payment, 1, D(10)), Row(LedgerKind.Payment, 3, D(3)) };
        var refunds = new[] { Row(LedgerKind.Refund, 1, D(9)) };

        Assert.Equal("P3 R1 P1", Ids(LedgerRules.MergePage(payments, refunds, 0, 10, LedgerOrder.Oldest)));
    }

    [Fact]
    public void On_the_same_day_the_time_of_entry_decides_and_then_a_refund_comes_after_its_payment()
    {
        var early = new DateTime(2027, 3, 5, 8, 0, 0);
        var late = new DateTime(2027, 3, 5, 17, 0, 0);

        var sameTime = LedgerRules.MergePage(
            [Row(LedgerKind.Payment, 1, D(5), early)], [Row(LedgerKind.Refund, 1, D(5), early)], 0, 10, LedgerOrder.Newest);
        Assert.Equal("R1 P1", Ids(sameTime));   // newest first: the refund is above the payment it returns

        var differentTime = LedgerRules.MergePage(
            [Row(LedgerKind.Payment, 1, D(5), late)], [Row(LedgerKind.Refund, 1, D(5), early)], 0, 10, LedgerOrder.Newest);
        Assert.Equal("P1 R1", Ids(differentTime));
    }

    [Fact]
    public void A_page_beyond_the_end_is_empty()
        => Assert.Empty(LedgerRules.MergePage([Row(LedgerKind.Payment, 1, D(1))], [], 5, 10, LedgerOrder.Newest));

    [Theory]
    [InlineData(0, 7, LedgerOrder.Newest)]
    [InlineData(7, 7, LedgerOrder.Newest)]
    [InlineData(20, 10, LedgerOrder.Newest)]
    [InlineData(0, 10, LedgerOrder.Oldest)]
    [InlineData(20, 10, LedgerOrder.Oldest)]
    public void Taking_only_the_window_of_each_source_gives_the_same_page_as_merging_everything(int skip, int take, LedgerOrder order)
    {
        var random = new Random(42);   // many equal dates on purpose, to test the tie-breakers
        var payments = Enumerable.Range(1, 30).Select(i => Row(LedgerKind.Payment, i, D(1).AddDays(random.Next(0, 12)))).ToList();
        var refunds = Enumerable.Range(1, 30).Select(i => Row(LedgerKind.Refund, i, D(1).AddDays(random.Next(0, 12)))).ToList();

        List<LedgerRow> Sorted(List<LedgerRow> rows)
        {
            var copy = rows.ToList();
            Comparison<LedgerRow> comparison = order == LedgerOrder.Oldest ? LedgerRules.Compare : (a, b) => LedgerRules.Compare(b, a);
            copy.Sort(comparison);
            return copy;
        }

        var expected = LedgerRules.MergePage(payments, refunds, skip, take, order);

        // what the database gives: each source ordered, cut after (skip + take) rows
        var window = skip + take;
        var actual = LedgerRules.MergePage(Sorted(payments).Take(window), Sorted(refunds).Take(window), skip, take, order);

        Assert.Equal(Ids(expected), Ids(actual));
    }

    // ---------- totals ----------
    [Fact]
    public void Totals_are_per_currency_and_never_added_across_currencies()
    {
        var totals = LedgerRules.MergeTotals(
            [new CurrencyFlow("BAM", 900m, 0m), new CurrencyFlow("EUR", 460.16m, 0m), new CurrencyFlow("BAM", 100m, 50m)],
            [new CurrencyFlow("EUR", 0m, 20m), new CurrencyFlow("BAM", 39.12m, 0m)]);

        Assert.Equal(["BAM", "EUR"], totals.Select(t => t.CurrencyCode));

        var bam = totals.Single(t => t.CurrencyCode == "BAM");
        Assert.Equal(1039.12m, bam.Incoming);
        Assert.Equal(50m, bam.Outgoing);
        Assert.Equal(989.12m, bam.Net);

        var eur = totals.Single(t => t.CurrencyCode == "EUR");
        Assert.Equal(460.16m, eur.Incoming);
        Assert.Equal(20m, eur.Outgoing);
        Assert.Equal(440.16m, eur.Net);
    }

    [Fact]
    public void No_flows_give_no_totals()
        => Assert.Empty(LedgerRules.MergeTotals([], []));
}

public class LedgerMapperTests
{
    private static LedgerRow Payment() => new()
    {
        Kind = LedgerKind.Payment, Id = 5, Date = new DateOnly(2027, 3, 1), CreatedAtUtc = new DateTime(2027, 3, 1, 9, 0, 0),
        TxStatus = TransactionStatus.Completed, Purpose = TransactionPurpose.Rent,
        ContractId = 7, ContractType = ContractType.Rent, PropertyTitle = "Stan u Sarajevu",
        ReceiverId = 10, ReceiverName = "Amir Hadžić", PayerId = 20, PayerName = "Emir Begić",
        Amount = 460.16m, CurrencyCode = "EUR", SourceAmount = 900m, SourceCurrencyCode = "BAM", AppliedRate = 0.511292m,
        RateValidFromUtc = new DateTime(2027, 1, 1), ContractAmount = 900m, ContractCurrencyCode = "BAM",
        Refunded = 20m, PendingRefund = 5m, RefundCount = 2
    };

    private static LedgerRow Refund() => new()
    {
        Kind = LedgerKind.Refund, Id = 3, Date = new DateOnly(2027, 3, 9), CreatedAtUtc = new DateTime(2027, 3, 9, 9, 0, 0),
        RfStatus = RefundStatus.Pending, Purpose = TransactionPurpose.Rent,
        ContractId = 7, ContractType = ContractType.Rent, PropertyTitle = "Stan u Sarajevu",
        ReceiverId = 10, ReceiverName = "Amir Hadžić", PayerId = 20, PayerName = "Emir Begić",
        Amount = 20m, CurrencyCode = "EUR", SourceAmount = 20m, SourceCurrencyCode = "EUR", AppliedRate = 1m,
        ContractAmount = 39.12m, ContractCurrencyCode = "BAM", Text = "Dogovoreno umanjenje",
        OriginalTransactionId = 5, OriginalPaymentDate = new DateOnly(2027, 3, 1), OriginalPaidAmount = 460.16m,
        OriginalPaidCurrencyCode = "EUR", OriginalStatus = TransactionStatus.Completed
    };

    [Fact]
    public void A_payment_and_a_refund_have_the_same_fields_and_differ_only_in_what_depends_on_the_kind()
    {
        var payment = LedgerMapper.ToDto(Payment(), userId: 10, allRecords: false);
        var refund = LedgerMapper.ToDto(Refund(), userId: 10, allRecords: false);

        Assert.Equal("RF-N-000007", payment.DocumentNumber);
        Assert.Equal(payment.DocumentNumber, refund.DocumentNumber);

        // a payment shows how much of it was returned, a refund shows the payment it returns
        Assert.Null(payment.Original);
        Assert.Equal(2, payment.Refunds!.Count);
        Assert.Equal(20m, payment.Refunds.Refunded);
        Assert.Equal(5m, payment.Refunds.Pending);

        Assert.Null(refund.Refunds);
        Assert.Equal(5, refund.Original!.TransactionId);
        Assert.Equal(460.16m, refund.Original.PaidAmount);
        Assert.Equal("EUR", refund.Original.PaidCurrencyCode);
        Assert.Equal(LedgerStatus.Completed, refund.Original.Status);
        Assert.Equal(LedgerStatus.Pending, refund.Status);
    }

    [Fact]
    public void The_conversion_is_shown_only_when_the_currencies_differ()
    {
        var payment = LedgerMapper.ToDto(Payment(), 10, false);
        Assert.True(payment.Converted);
        Assert.Equal(900m, payment.SourceAmount);
        Assert.Equal("BAM", payment.SourceCurrencyCode);
        Assert.Equal(0.511292m, payment.AppliedRate);

        var refund = LedgerMapper.ToDto(Refund(), 10, false);   // returned in the currency of the payment
        Assert.False(refund.Converted);
        Assert.Equal(1m, refund.AppliedRate);
    }

    [Fact]
    public void The_direction_is_seen_from_the_person_who_looks()
    {
        Assert.Equal(LedgerDirection.Incoming, LedgerMapper.ToDto(Payment(), 10, false).Direction);   // landlord
        Assert.Equal(LedgerDirection.Outgoing, LedgerMapper.ToDto(Payment(), 20, false).Direction);   // tenant
        Assert.Equal(LedgerDirection.Outgoing, LedgerMapper.ToDto(Refund(), 10, false).Direction);
        Assert.Equal(LedgerDirection.Incoming, LedgerMapper.ToDto(Refund(), 20, false).Direction);
    }

    [Fact]
    public void The_view_of_all_records_has_no_direction()
    {
        Assert.Equal(LedgerDirection.None, LedgerMapper.ToDto(Payment(), 99, allRecords: true).Direction);
        Assert.Equal(LedgerDirection.None, LedgerMapper.ToDto(Refund(), 99, allRecords: true).Direction);
    }

    [Fact]
    public void Payment_and_refund_statuses_are_shown_as_one_status()
    {
        var payment = Payment();
        payment.TxStatus = TransactionStatus.Failed;
        Assert.Equal(LedgerStatus.Failed, LedgerMapper.StatusOf(payment));

        var refund = Refund();
        refund.RfStatus = RefundStatus.Completed;
        Assert.Equal(LedgerStatus.Completed, LedgerMapper.StatusOf(refund));
    }
}