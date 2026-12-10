using RentFlow.Application.Modules.Currencies.Common;
using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Shared.Options;
using Microsoft.Extensions.Configuration;
using Xunit;

public class CurrencyRulesTests
{
    [Theory]
    [InlineData(0.125, 0.13)]    // the midpoint goes away from zero (banker's rounding would give 0.12)
    [InlineData(0.124, 0.12)]
    [InlineData(0.126, 0.13)]
    [InlineData(-0.125, -0.13)]
    [InlineData(2.675, 2.68)]
    public void Amounts_are_rounded_commercially_to_two_decimals(double value, double expected)
        => Assert.Equal((decimal)expected, CurrencyRules.RoundAmount((decimal)value));

    [Fact]
    public void Rates_are_rounded_to_six_decimals()
        => Assert.Equal(0.511292m, CurrencyRules.RoundRate(0.5112919m));

    [Fact]
    public void A_rate_valid_during_the_payment_day_already_applies_to_it()
    {
        var cutoff = CurrencyRules.RateCutoff(new DateOnly(2027, 3, 10));

        Assert.Equal(new DateTime(2027, 3, 11), cutoff);
        Assert.True(new DateTime(2027, 3, 10, 18, 0, 0) < cutoff);    // valid from 18:00 that day: applies
        Assert.False(new DateTime(2027, 3, 11, 0, 0, 0) < cutoff);    // valid from the next day: does not
    }

    [Fact]
    public void The_cutoff_of_the_last_date_does_not_overflow()
        => Assert.Equal(DateTime.MaxValue, CurrencyRules.RateCutoff(DateOnly.MaxValue));

    [Theory]
    [InlineData("BAM", true)]
    [InlineData("eur", true)]    // codes are compared without regard to case
    [InlineData("USD", false)]
    public void Only_configured_currencies_are_supported(string code, bool expected)
        => Assert.Equal(expected, CurrencyRules.IsSupported(code, ["BAM", "EUR"]));

    [Fact]
    public void Valid_configuration_has_no_error()
        => Assert.Null(CurrencyRules.ValidateOptions("BAM", ["BAM", "EUR"]));

    [Fact]
    public void Binding_supported_currencies_does_not_duplicate_configured_values()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Currencies:Supported:0"] = "BAM",
                ["Currencies:Supported:1"] = "EUR"
            })
            .Build();
        var options = new CurrencyOptions();

        configuration.GetSection(CurrencyOptions.SectionName).Bind(options);

        Assert.Equal(["BAM", "EUR"], options.Supported);
    }

    [Theory]
    [InlineData("BAM", new string[0])]                       // nothing supported
    [InlineData("BAM", new[] { "BAM", "BAM" })]              // duplicate
    [InlineData("BAM", new[] { "BAM", "EURO" })]             // not a three-letter code
    [InlineData("BAM", new[] { "EUR" })]                     // base currency not supported
    [InlineData("", new[] { "BAM" })]                        // no base currency
    public void Invalid_configuration_is_reported(string baseCurrency, string[] supported)
        => Assert.NotNull(CurrencyRules.ValidateOptions(baseCurrency, supported));
}

public class ConversionRulesTests
{
    private const decimal EurToBam = 1.95583m;

    [Theory]
    [InlineData(900, 460.16)]
    [InlineData(100, 51.13)]
    [InlineData(0.01, 0.01)]
    public void Km_to_euro_follows_the_documented_examples(double km, double euro)
        => Assert.Equal((decimal)euro, MoneyMath.Convert((decimal)km, 1m, EurToBam));

    [Theory]
    [InlineData(100, 195.58)]
    [InlineData(1000, 1955.83)]
    [InlineData(0.01, 0.02)]
    public void Euro_to_km_follows_the_documented_examples(double euro, double km)
        => Assert.Equal((decimal)km, MoneyMath.Convert((decimal)euro, EurToBam, 1m));

    [Fact]
    public void The_midpoint_is_rounded_away_from_zero()
        => Assert.Equal(0.13m, MoneyMath.Convert(0.25m, 1m, 2m));   // 0.125 exactly

    [Fact]
    public void A_conversion_back_can_differ_by_a_cent()
    {
        var euro = MoneyMath.Convert(900m, 1m, EurToBam);
        Assert.Equal(460.16m, euro);
        Assert.Equal(899.99m, MoneyMath.Convert(euro, EurToBam, 1m));   // why the obligation is settled in the contract currency
    }

    [Fact]
    public void The_stored_rate_is_the_rate_from_source_to_target_with_six_decimals()
    {
        Assert.Equal(0.511292m, MoneyMath.CrossRate(1m, EurToBam));
        Assert.Equal(1.955830m, MoneyMath.CrossRate(EurToBam, 1m));
    }

    [Fact]
    public void The_converted_amount_does_not_depend_on_the_rounded_stored_rate()
    {
        // 900 x 0.511292 = 460.1628, 900 x 0.5112919... = 460.16271: both give 460.16 here, but the converter
        // always uses the full rates, and PaidAmount is the authoritative value
        var viaStoredRate = CurrencyRulesRound(900m * MoneyMath.CrossRate(1m, EurToBam));
        Assert.Equal(viaStoredRate, MoneyMath.Convert(900m, 1m, EurToBam));

        static decimal CurrencyRulesRound(decimal v) => CurrencyRules.RoundAmount(v);
    }

    [Theory]
    [InlineData(0, 1)]
    [InlineData(1, 0)]
    [InlineData(-1, 1)]
    public void Non_positive_rates_are_refused(double from, double to)
        => Assert.Throws<ArgumentOutOfRangeException>(() => MoneyMath.Convert(100m, (decimal)from, (decimal)to));
}