using RentFlow.Application.Modules.Refunds.Common;
using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Domain.Enums;
using Xunit;

public class RefundRulesTests
{
    private static readonly DateOnly Today = new(2027, 3, 10);

    [Theory]
    [InlineData(TransactionStatus.Completed, ContractType.Rent, ContractStatus.Active, true)]
    [InlineData(TransactionStatus.Completed, ContractType.Rent, ContractStatus.Completed, true)]     // a deposit is returned after the tenancy
    [InlineData(TransactionStatus.Completed, ContractType.Rent, ContractStatus.Terminated, true)]
    [InlineData(TransactionStatus.Completed, ContractType.Sale, ContractStatus.Active, true)]
    [InlineData(TransactionStatus.Completed, ContractType.Sale, ContractStatus.Terminated, true)]
    [InlineData(TransactionStatus.Completed, ContractType.Sale, ContractStatus.Completed, false)]    // the property has been sold
    [InlineData(TransactionStatus.Pending, ContractType.Rent, ContractStatus.Active, false)]         // nothing was received yet
    [InlineData(TransactionStatus.Failed, ContractType.Rent, ContractStatus.Active, false)]
    public void CanRefund_follows_the_table(TransactionStatus payment, ContractType type, ContractStatus status, bool allowed)
        => Assert.Equal(allowed, RefundRules.CanRefund(payment, type, status) is null);

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(100_000_001)]
    public void Invalid_amounts_are_rejected(double amount)
        => Assert.NotEmpty(RefundRules.ValidateAmount((decimal)amount));

    [Fact]
    public void Amount_with_three_decimals_is_rejected()
        => Assert.NotEmpty(RefundRules.ValidateAmount(10.123m));

    [Theory]
    [InlineData(0, true)]     // today
    [InlineData(1, true)]     // tomorrow is tolerated
    [InlineData(2, false)]    // the future
    public void Future_dates_are_rejected_beyond_the_tolerance(int daysAhead, bool valid)
        => Assert.Equal(valid, RefundRules.ValidateDate(Today.AddDays(daysAhead), new DateOnly(2027, 3, 1), Today).Count == 0);

    [Fact]
    public void A_refund_cannot_be_dated_before_the_payment()
        => Assert.Contains(RefundRules.ValidateDate(new DateOnly(2027, 2, 28), new DateOnly(2027, 3, 1), Today), e => e.Field == "RefundDate");

    [Fact]
    public void The_refund_may_be_dated_on_the_day_of_the_payment()
        => Assert.Empty(RefundRules.ValidateDate(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 1), Today));

    [Theory]
    [InlineData(null)]
    [InlineData("   ")]
    public void A_reason_is_required(string? reason) => Assert.NotNull(RefundRules.ValidateReason(reason));

    [Fact]
    public void A_too_long_reason_is_rejected() => Assert.NotNull(RefundRules.ValidateReason(new string('x', 501)));

    [Fact]
    public void A_normal_reason_is_accepted() => Assert.Null(RefundRules.ValidateReason("Stan nije predat u dogovorenom stanju."));

    [Theory]
    [InlineData(RefundStatus.Pending, TransactionAction.Confirm, RefundStatus.Completed)]
    [InlineData(RefundStatus.Pending, TransactionAction.Fail, RefundStatus.Failed)]
    public void Only_a_pending_refund_can_be_decided(RefundStatus from, TransactionAction action, RefundStatus expected)
        => Assert.Equal(expected, RefundStatusRules.Apply(from, action));

    [Theory]
    [InlineData(RefundStatus.Completed)]
    [InlineData(RefundStatus.Failed)]
    public void Completed_and_failed_refunds_are_final(RefundStatus status)
    {
        foreach (var action in Enum.GetValues<TransactionAction>())
            Assert.Null(RefundStatusRules.Apply(status, action));
    }
}

public class RefundMathTests
{
    [Fact]
    public void A_partial_refund_undoes_a_proportional_share()
        // 900.00 KM paid as 460.16 EUR: 20.00 EUR of it is 39.1168 KM, rounded to 39.12
        => Assert.Equal(39.12m, RefundMath.ContractEffect(460.16m, 900m, 0m, 0m, 20m));

    [Fact]
    public void The_last_refund_undoes_exactly_what_is_left()
    {
        var first = RefundMath.ContractEffect(460.16m, 900m, 0m, 0m, 20m);
        var last = RefundMath.ContractEffect(460.16m, 900m, 20m, first, 440.16m);   // uses up the rest of the payment

        Assert.Equal(860.88m, last);
        Assert.Equal(900m, first + last);    // not a cent lost to rounding
    }

    [Fact]
    public void Several_partial_refunds_always_add_up_to_the_original_amount()
    {
        // 3.00 EUR paid for 5.87 KM, returned in three parts of 1.00: 1.96 + 1.96 + the rest
        var a = RefundMath.ContractEffect(3m, 5.87m, 0m, 0m, 1m);
        var b = RefundMath.ContractEffect(3m, 5.87m, 1m, a, 1m);
        var c = RefundMath.ContractEffect(3m, 5.87m, 2m, a + b, 1m);

        Assert.Equal(new[] { 1.96m, 1.96m, 1.95m }, new[] { a, b, c });
        Assert.Equal(5.87m, a + b + c);
    }

    [Fact]
    public void A_refund_in_the_currency_of_the_contract_undoes_the_same_amount()
        => Assert.Equal(300m, RefundMath.ContractEffect(900m, 900m, 0m, 0m, 300m));

    [Fact]
    public void A_full_refund_undoes_the_whole_obligation()
        => Assert.Equal(900m, RefundMath.ContractEffect(900m, 900m, 0m, 0m, 900m));

    [Fact]
    public void The_effect_never_exceeds_what_is_left_and_never_goes_below_zero()
    {
        // earlier refunds were rounded up and already used more than their share
        Assert.Equal(0m, RefundMath.ContractEffect(3m, 5.87m, 2m, 5.90m, 1m));
        Assert.Equal(0.5m, RefundMath.ContractEffect(100m, 100m, 10m, 99.5m, 10m));
    }

    [Fact]
    public void A_payment_of_zero_cannot_be_refunded()
        => Assert.Throws<ArgumentOutOfRangeException>(() => RefundMath.ContractEffect(0m, 100m, 0m, 0m, 10m));
}

public class RefundConversionTests
{
    [Fact]
    public void A_refund_in_another_currency_uses_the_same_conversion_check_as_a_payment()
    {
        // 100.00 KM paid in KM, returned in euro on the day of the refund
        var snapshot = new ConversionSnapshot(
            "BAM", "BAM", 100m, 1m, "EUR", 51.13m, 1.95583m, 0.511292m,
            new DateOnly(2027, 3, 10), 5, new DateTime(2027, 1, 1), 1);

        Assert.Empty(ConversionVerifier.Check(snapshot));
        Assert.Equal(51.13m, ConversionVerifier.Recalculate(snapshot));
    }

    [Fact]
    public void A_refund_in_the_currency_of_the_payment_needs_no_rate()
    {
        var snapshot = new ConversionSnapshot("BAM", "EUR", 20m, 1m, "EUR", 20m, 1m, 1m, new DateOnly(2027, 3, 10), null, null, 1);
        Assert.Empty(ConversionVerifier.Check(snapshot));
    }
}

public class PaymentSummariesWithRefundsTests
{
    private static readonly DateOnly Today = new(2027, 3, 10);

    [Fact]
    public void A_completed_refund_reopens_the_installment()
    {
        var installments = new[] { new InstallmentFacts(1, new DateOnly(2027, 1, 1), 900m, InstallmentStatus.Unpaid) };
        var payments = new[] { new PaymentFacts(TransactionPurpose.Rent, TransactionStatus.Completed, 900m, 1, Refunded: 100m) };

        var list = PaymentSummaries.Installments(installments, payments, Today);

        Assert.Equal(800m, list[0].Paid);
        Assert.Equal(100m, list[0].Remaining);
        Assert.True(list[0].IsOverdue);
    }

    [Fact]
    public void Refunds_reduce_the_paid_total_of_the_summary()
    {
        var payments = new[]
        {
            new PaymentFacts(TransactionPurpose.Sale, TransactionStatus.Completed, 45_000m, null, Refunded: 5_000m)
        };

        var summary = PaymentSummaries.Summary(ContractType.Sale, 45_000m, null, [], payments);

        Assert.Equal(40_000m, summary.Paid);
        Assert.Equal(5_000m, summary.Remaining);
    }
}