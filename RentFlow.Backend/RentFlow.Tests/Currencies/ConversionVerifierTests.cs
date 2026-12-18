using RentFlow.Application.Modules.Transactions.Common;
using Xunit;

public class ConversionVerifierTests
{
    private static readonly DateOnly Day = new(2027, 3, 10);

    // 900.00 KM paid in euro: 900 x 1 / 1.95583 = 460.16, stored rate 1 KM = 0.511292 EUR
    private static ConversionSnapshot KmToEur(
        decimal paid = 460.16m, decimal applied = 0.511292m, int? rateId = 5, DateTime? validFrom = null, int version = 1)
        => new("BAM", "BAM", 900m, 1m, "EUR", paid, 1.95583m, applied, Day, rateId,
               rateId is null ? null : validFrom ?? new DateTime(2027, 1, 1), version);

    private static ConversionSnapshot Same(decimal paid = 900m)
        => new("BAM", "BAM", 900m, 1m, "BAM", paid, 1m, 1m, Day, null, null, 1);

    [Fact]
    public void A_correct_conversion_is_consistent()
        => Assert.Empty(ConversionVerifier.Check(KmToEur()));

    [Fact]
    public void A_correct_conversion_in_the_other_direction_is_consistent()
    {
        var s = new ConversionSnapshot("BAM", "EUR", 100m, 1.95583m, "BAM", 195.58m, 1m, 1.95583m, Day, 5, new DateTime(2027, 1, 1), 1);
        Assert.Empty(ConversionVerifier.Check(s));
    }

    [Fact]
    public void A_payment_in_the_contract_currency_is_consistent()
        => Assert.Empty(ConversionVerifier.Check(Same()));

    [Fact]
    public void A_changed_paid_amount_is_detected()
    {
        var problems = ConversionVerifier.Check(KmToEur(paid: 460.17m));
        Assert.Contains(problems, p => p.Contains("ne odgovara preračunu"));
    }

    [Fact]
    public void A_changed_applied_rate_is_detected()
        => Assert.Contains(ConversionVerifier.Check(KmToEur(applied: 1.95583m)), p => p.Contains("Primijenjeni kurs"));

    [Fact]
    public void A_missing_rate_reference_is_detected()
        => Assert.Contains(ConversionVerifier.Check(KmToEur(rateId: null)), p => p.Contains("Nedostaje podatak o korištenom kursu"));

    [Fact]
    public void A_rate_that_was_not_valid_on_the_payment_day_is_detected()
        => Assert.Contains(ConversionVerifier.Check(KmToEur(validFrom: new DateTime(2027, 3, 11))), p => p.Contains("nije važio"));

    [Fact]
    public void A_rate_that_became_valid_during_the_payment_day_is_fine()
        => Assert.Empty(ConversionVerifier.Check(KmToEur(validFrom: new DateTime(2027, 3, 10, 18, 0, 0))));

    [Fact]
    public void The_base_currency_must_have_the_rate_one()
    {
        var s = new ConversionSnapshot("BAM", "BAM", 900m, 2m, "EUR", 460.16m, 1.95583m, 0.511292m, Day, 5, new DateTime(2027, 1, 1), 1);
        Assert.Contains(ConversionVerifier.Check(s), p => p.Contains("osnovne valute"));
    }

    [Fact]
    public void Same_currency_with_a_different_paid_amount_is_detected()
        => Assert.Contains(ConversionVerifier.Check(Same(paid: 899.99m)), p => p.Contains("plaćeni iznos se razlikuje"));

    [Fact]
    public void Same_currency_with_a_stored_rate_reference_is_detected()
    {
        var s = Same() with { ExchangeRateId = 5 };
        Assert.Contains(ConversionVerifier.Check(s), p => p.Contains("sačuvan podatak o kursu"));
    }

    [Fact]
    public void Non_positive_rates_are_detected_without_throwing()
    {
        var s = KmToEur() with { PaidRateToBase = 0m };
        Assert.Contains(ConversionVerifier.Check(s), p => p.Contains("Kursevi"));
        Assert.Null(ConversionVerifier.Recalculate(s));
    }

    [Fact]
    public void An_unknown_rule_version_is_reported_instead_of_guessed()
    {
        var problems = ConversionVerifier.Check(KmToEur(version: 99));
        Assert.Single(problems);
        Assert.Contains("verzija", problems[0]);
    }

    [Fact]
    public void A_later_rate_does_not_change_how_an_earlier_payment_verifies()
    {
        var stored = KmToEur();

        // the rate list changes afterwards: new payments get a different amount...
        var newerPayment = MoneyMath.Convert(900m, 1m, 2.0m);
        Assert.Equal(450.00m, newerPayment);
        Assert.NotEqual(stored.PaidAmount, newerPayment);

        // ...but the stored snapshot only ever looks at its own rates, so the old payment still verifies
        Assert.Empty(ConversionVerifier.Check(stored));
        Assert.Equal(460.16m, ConversionVerifier.Recalculate(stored));
    }
}

public class ConversionExplainerTests
{
    private static readonly DateOnly Day = new(2027, 3, 10);

    private static ConversionSnapshot KmToEur()
        => new("BAM", "BAM", 900m, 1m, "EUR", 460.16m, 1.95583m, 0.511292m, Day, 5, new DateTime(2027, 1, 1), 1);

    [Fact]
    public void The_formula_shows_the_amounts_and_the_rates()
        => Assert.Equal("900,00 KM × 1,00 ÷ 1,95583 = 460,16 EUR", ConversionExplainer.Formula(KmToEur()));

    [Fact]
    public void The_steps_explain_the_rates_the_date_and_the_rounding()
    {
        var steps = ConversionExplainer.Steps(KmToEur());

        Assert.Contains(steps, s => s == "1 EUR = 1,95583 BAM");
        Assert.DoesNotContain(steps, s => s.StartsWith("1 BAM"));                       
        Assert.Contains(steps, s => s.Contains("10.03.2027.") && s.Contains("01.01.2027."));
        Assert.Contains(steps, s => s == "Primijenjeni kurs: 1 BAM = 0,511292 EUR");
        Assert.Contains(steps, s => s.Contains("zaokružen"));
    }

    [Fact]
    public void A_payment_in_the_contract_currency_says_that_no_conversion_took_place()
    {
        var same = new ConversionSnapshot("BAM", "BAM", 900m, 1m, "BAM", 900m, 1m, 1m, Day, null, null, 1);
        var steps = ConversionExplainer.Steps(same);

        Assert.Equal(2, steps.Count);
        Assert.Contains("preračun nije potreban", steps[1]);
        Assert.Contains("bez preračuna", ConversionExplainer.Formula(same));
    }
}