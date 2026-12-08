using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Domain.Enums;
using Xunit;

public class TransactionRulesTests
{
    private static readonly DateOnly Today = new(2027, 3, 10);

    [Theory]
    [InlineData(TransactionPurpose.Rent, ContractType.Rent, ContractStatus.Active, true)]
    [InlineData(TransactionPurpose.Rent, ContractType.Rent, ContractStatus.Terminated, true)]   // arrears
    [InlineData(TransactionPurpose.Rent, ContractType.Rent, ContractStatus.Draft, false)]
    [InlineData(TransactionPurpose.Rent, ContractType.Sale, ContractStatus.Active, false)]
    [InlineData(TransactionPurpose.Deposit, ContractType.Rent, ContractStatus.Draft, true)]
    [InlineData(TransactionPurpose.Deposit, ContractType.Rent, ContractStatus.Completed, false)]
    [InlineData(TransactionPurpose.Sale, ContractType.Sale, ContractStatus.Draft, true)]
    [InlineData(TransactionPurpose.Sale, ContractType.Sale, ContractStatus.Completed, false)]
    [InlineData(TransactionPurpose.Sale, ContractType.Rent, ContractStatus.Active, false)]
    [InlineData(TransactionPurpose.Other, ContractType.Rent, ContractStatus.Active, true)]
    [InlineData(TransactionPurpose.Other, ContractType.Sale, ContractStatus.Terminated, false)]
    public void CanRecord_follows_the_table(TransactionPurpose purpose, ContractType type, ContractStatus status, bool allowed)
        => Assert.Equal(allowed, TransactionRules.CanRecord(purpose, type, status) is null);

    [Fact]
    public void Allowed_purposes_of_an_active_rental()
        => Assert.Equal(
            new[] { TransactionPurpose.Rent, TransactionPurpose.Deposit, TransactionPurpose.Other },
            TransactionRules.AllowedPurposes(ContractType.Rent, ContractStatus.Active));

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(100_000_001)]
    public void Invalid_amounts_are_rejected(double amount)
        => Assert.NotEmpty(TransactionRules.ValidateAmount((decimal)amount));

    [Fact]
    public void Amount_with_three_decimals_is_rejected()
        => Assert.NotEmpty(TransactionRules.ValidateAmount(10.123m));

    [Fact]
    public void Valid_amount_has_no_errors()
        => Assert.Empty(TransactionRules.ValidateAmount(650.50m));

    [Theory]
    [InlineData(0, true)]    // today
    [InlineData(1, true)]    // tomorrow is tolerated
    [InlineData(2, false)]   // two days ahead
    public void Future_dates_are_rejected_beyond_the_tolerance(int daysAhead, bool valid)
        => Assert.Equal(valid, TransactionRules.ValidatePaymentDate(
            Today.AddDays(daysAhead), new DateOnly(2027, 3, 1), Today).Count == 0);

    [Fact]
    public void Payment_before_the_request_is_rejected()
        => Assert.Contains(TransactionRules.ValidatePaymentDate(new DateOnly(2027, 2, 28), new DateOnly(2027, 3, 1), Today),
                           e => e.Field == "PaymentDate");

    [Fact]
    public void Other_payments_need_a_note()
    {
        Assert.NotNull(TransactionRules.ValidateNote(TransactionPurpose.Other, "  "));
        Assert.Null(TransactionRules.ValidateNote(TransactionPurpose.Other, "Komunalije"));
        Assert.Null(TransactionRules.ValidateNote(TransactionPurpose.Rent, null));
    }

    [Fact]
    public void Too_long_note_is_rejected()
        => Assert.NotNull(TransactionRules.ValidateNote(TransactionPurpose.Rent, new string('x', 501)));
}

public class TransactionStatusRulesTests
{
    [Theory]
    [InlineData(TransactionStatus.Pending, TransactionAction.Confirm, TransactionStatus.Completed)]
    [InlineData(TransactionStatus.Pending, TransactionAction.Fail, TransactionStatus.Failed)]
    public void Only_pending_transactions_can_be_decided(TransactionStatus from, TransactionAction action, TransactionStatus expected)
        => Assert.Equal(expected, TransactionStatusRules.Apply(from, action));

    [Theory]
    [InlineData(TransactionStatus.Completed)]
    [InlineData(TransactionStatus.Failed)]
    public void Completed_and_failed_are_final(TransactionStatus status)
    {
        foreach (var action in Enum.GetValues<TransactionAction>())
            Assert.Null(TransactionStatusRules.Apply(status, action));
    }
}

public class MoneyMathTests
{
    private const decimal EurToBam = 1.95583m;

    [Fact]
    public void Same_currency_rate_needs_no_conversion()
        => Assert.Equal(900m, MoneyMath.Convert(900m, 1m, 1m));

    [Fact]
    public void Km_to_euro()
        => Assert.Equal(460.16m, MoneyMath.Convert(900m, 1m, EurToBam));

    [Fact]
    public void Euro_to_km()
        => Assert.Equal(195.58m, MoneyMath.Convert(100m, EurToBam, 1m));

    [Fact]
    public void Cross_rate_is_stored_with_six_decimals()
        => Assert.InRange(MoneyMath.CrossRate(1m, EurToBam), 0.511291m, 0.511293m);

    [Fact]
    public void Rounding_goes_away_from_zero()
        => Assert.Equal(0.13m, MoneyMath.Round(0.125m));

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, -1)]
    public void Non_positive_rates_are_refused(double from, double to)
        => Assert.Throws<ArgumentOutOfRangeException>(() => MoneyMath.Convert(100m, (decimal)from, (decimal)to));
}

public class PaymentMathTests
{
    [Theory]
    [InlineData(900, 0, 900)]
    [InlineData(900, 400, 500)]
    [InlineData(900, 900, 0)]
    [InlineData(900, 1000, 0)]   // never negative
    public void Remaining_is_limit_minus_used(double limit, double used, double expected)
        => Assert.Equal((decimal)expected, PaymentMath.Remaining((decimal)limit, (decimal)used));

    [Fact]
    public void Installment_is_covered_when_confirmed_payments_reach_the_amount()
    {
        Assert.False(PaymentMath.IsCovered(900m, 899.99m));
        Assert.True(PaymentMath.IsCovered(900m, 900m));
    }
}

public class InstallmentScheduleTests
{
    [Fact]
    public void Six_months_give_six_installments_starting_on_the_start_day()
    {
        var dues = InstallmentSchedule.DueDates(new DateOnly(2027, 4, 1), new DateOnly(2027, 10, 1));
        Assert.Equal(6, dues.Count);
        Assert.Equal(new DateOnly(2027, 4, 1), dues[0]);
        Assert.Equal(new DateOnly(2027, 9, 1), dues[^1]);
    }

    [Fact]
    public void A_started_month_counts_as_a_whole_one()
        => Assert.Equal(7, InstallmentSchedule.DueDates(new DateOnly(2027, 4, 1), new DateOnly(2027, 10, 15)).Count);

    [Fact]
    public void Short_months_use_their_last_day_without_drifting()
    {
        var dues = InstallmentSchedule.DueDates(new DateOnly(2027, 1, 31), new DateOnly(2027, 4, 30));
        Assert.Equal(new[] { new DateOnly(2027, 1, 31), new DateOnly(2027, 2, 28), new DateOnly(2027, 3, 31) }, dues);
    }
}

public class PaymentSummariesTests
{
    private static readonly DateOnly Today = new(2027, 3, 10);

    private static readonly InstallmentFacts[] Installments =
    {
        new(1, new DateOnly(2027, 1, 1), 900m, InstallmentStatus.Paid),
        new(2, new DateOnly(2027, 2, 1), 900m, InstallmentStatus.Unpaid),   // overdue
        new(3, new DateOnly(2027, 4, 1), 900m, InstallmentStatus.Unpaid),
        new(4, new DateOnly(2027, 5, 1), 900m, InstallmentStatus.Cancelled)
    };

    private static readonly PaymentFacts[] Payments =
    {
        new(TransactionPurpose.Rent, TransactionStatus.Completed, 900m, 1),
        new(TransactionPurpose.Rent, TransactionStatus.Completed, 300m, 2),   // partly paid
        new(TransactionPurpose.Rent, TransactionStatus.Pending, 900m, 3),     // announced
        new(TransactionPurpose.Rent, TransactionStatus.Failed, 900m, 3),      // rejected: counts for nothing
        new(TransactionPurpose.Deposit, TransactionStatus.Completed, 900m, null),
        new(TransactionPurpose.Other, TransactionStatus.Completed, 50m, null)
    };

    [Fact]
    public void Installments_show_paid_pending_and_remaining()
    {
        var list = PaymentSummaries.Installments(Installments, Payments, Today);

        var second = list.Single(i => i.Id == 2);
        Assert.Equal(300m, second.Paid);
        Assert.Equal(600m, second.Remaining);
        Assert.True(second.IsOverdue);

        var third = list.Single(i => i.Id == 3);
        Assert.Equal(900m, third.Pending);
        Assert.Equal(0m, third.Remaining);

        Assert.Equal(0m, list.Single(i => i.Id == 4).Remaining);   // cancelled
    }

    [Fact]
    public void Rental_summary_adds_the_deposit_and_ignores_cancelled_installments()
    {
        var list = PaymentSummaries.Installments(Installments, Payments, Today);
        var summary = PaymentSummaries.Summary(ContractType.Rent, 900m, 900m, list, Payments);

        Assert.Equal(3 * 900m + 900m, summary.Agreed);      // three live installments + the deposit
        Assert.Equal(900m + 300m + 900m, summary.Paid);     // installment 1, part of 2, deposit
        Assert.Equal(900m, summary.Pending);
        Assert.Equal(600m, summary.Remaining);              // 3600 - 2100 - 900
        Assert.Equal(1, summary.OverdueCount);
        Assert.Equal(600m, summary.OverdueAmount);
        Assert.Equal(50m, summary.OtherPaid);
    }

    [Fact]
    public void Sale_summary_uses_the_price()
    {
        var payments = new[]
        {
            new PaymentFacts(TransactionPurpose.Sale, TransactionStatus.Completed, 30_000m, null),
            new PaymentFacts(TransactionPurpose.Sale, TransactionStatus.Pending, 5_000m, null)
        };

        var summary = PaymentSummaries.Summary(ContractType.Sale, 45_000m, null, [], payments);

        Assert.Equal(45_000m, summary.Agreed);
        Assert.Equal(10_000m, summary.Remaining);
    }
}