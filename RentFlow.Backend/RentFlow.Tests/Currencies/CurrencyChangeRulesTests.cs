using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Domain.Enums;
using Xunit;

public class CurrencyChangeRulesTests
{
    [Fact]
    public void A_pending_payment_can_change_its_currency()
        => Assert.Null(CurrencyChangeRules.CanChange(TransactionStatus.Pending));

    [Theory]
    [InlineData(TransactionStatus.Completed)]
    [InlineData(TransactionStatus.Failed)]
    public void A_payment_that_is_no_longer_pending_cannot(TransactionStatus status)
        => Assert.NotNull(CurrencyChangeRules.CanChange(status));

    [Fact]
    public void Choosing_the_current_currency_is_not_a_change()
    {
        Assert.NotNull(CurrencyChangeRules.ValidateSelection(1, 1));
        Assert.Null(CurrencyChangeRules.ValidateSelection(1, 2));
    }

    [Fact]
    public void A_too_long_note_is_rejected()
    {
        Assert.NotNull(CurrencyChangeRules.ValidateNote(new string('x', 501)));
        Assert.Null(CurrencyChangeRules.ValidateNote(new string('x', 500)));
        Assert.Null(CurrencyChangeRules.ValidateNote(null));
    }
}

public class PaymentReviewTests
{
    [Fact]
    public void A_client_that_sends_nothing_is_not_checked()
        => Assert.True(PaymentReview.Matches(null, null, 460.16m, 2));

    [Fact]
    public void The_reviewed_amount_must_be_exactly_what_is_saved()
    {
        Assert.True(PaymentReview.Matches(460.16m, null, 460.16m, 2));
        Assert.True(PaymentReview.Matches(460.160m, null, 460.16m, 2));    // the scale of the decimal does not matter
        Assert.False(PaymentReview.Matches(460.17m, null, 460.16m, 2));
    }

    [Fact]
    public void The_reviewed_currency_must_be_the_one_that_is_saved()
    {
        Assert.True(PaymentReview.Matches(null, 2, 460.16m, 2));
        Assert.False(PaymentReview.Matches(null, 1, 460.16m, 2));
    }

    [Fact]
    public void When_both_are_sent_both_must_match()
    {
        Assert.True(PaymentReview.Matches(460.16m, 2, 460.16m, 2));
        Assert.False(PaymentReview.Matches(460.16m, 1, 460.16m, 2));
        Assert.False(PaymentReview.Matches(450m, 2, 460.16m, 2));
    }
}

public class ChangingTheCurrencyTests
{
    private static readonly DateOnly Day = new(2027, 3, 10);
    private const decimal EurToBam = 1.95583m;

    [Fact]
    public void Changing_from_km_to_euro_gives_a_consistent_conversion()
    {
        // 900.00 KM owed, now paid in euro
        var paid = MoneyMath.Convert(900m, 1m, EurToBam);
        var snapshot = new ConversionSnapshot("BAM", "BAM", 900m, 1m, "EUR", paid, EurToBam,
            MoneyMath.CrossRate(1m, EurToBam), Day, 5, new DateTime(2027, 1, 1), 1);

        Assert.Equal(460.16m, paid);
        Assert.Empty(ConversionVerifier.Check(snapshot));
    }

    [Fact]
    public void Changing_back_to_the_currency_of_the_contract_needs_no_rate()
    {
        var snapshot = new ConversionSnapshot("BAM", "BAM", 900m, 1m, "BAM", 900m, 1m, 1m, Day, null, null, 1);
        Assert.Empty(ConversionVerifier.Check(snapshot));
    }

    [Fact]
    public void A_new_rate_between_the_preview_and_the_change_is_detected()
    {
        var reviewed = MoneyMath.Convert(900m, 1m, 1.95583m);   // what the person saw
        var now = MoneyMath.Convert(900m, 1m, 2.0m);            // a new rate arrived

        Assert.False(PaymentReview.Matches(reviewed, null, now, 2));
    }

    [Fact]
    public void A_contract_in_euro_paid_in_km_is_converted_the_other_way()
    {
        // 100.00 EUR owed, now paid in KM
        var paid = MoneyMath.Convert(100m, EurToBam, 1m);
        var snapshot = new ConversionSnapshot("BAM", "EUR", 100m, EurToBam, "BAM", paid, 1m,
            MoneyMath.CrossRate(EurToBam, 1m), Day, 5, new DateTime(2027, 1, 1), 1);

        Assert.Equal(195.58m, paid);
        Assert.Empty(ConversionVerifier.Check(snapshot));
    }
}