using RentFlow.Application.Modules.Sales.Common;
using Xunit;

public class SaleTermsRulesTests
{
    private static readonly DateOnly Today = new(2027, 3, 10);

    [Fact]
    public void Negotiable_listing_accepts_any_positive_price()
        => Assert.Empty(SaleTermsRules.ValidatePrice(170_000m, 1, 185_000m, 1, negotiable: true));

    [Fact]
    public void Price_equal_to_the_listing_is_valid_even_when_not_negotiable()
        => Assert.Empty(SaleTermsRules.ValidatePrice(185_000m, 1, 185_000m, 1, negotiable: false));

    [Theory]
    [InlineData(170_000, 1)]   // different price
    [InlineData(185_000, 2)]   // same price, different currency
    public void Non_negotiable_listing_requires_the_listed_price_and_currency(double price, int currencyId)
        => Assert.Contains(SaleTermsRules.ValidatePrice((decimal)price, currencyId, 185_000m, 1, negotiable: false),
                           e => e.Field == "Price");

    [Theory]
    [InlineData(0)]
    [InlineData(-1)]
    [InlineData(100_000_001)]
    public void Invalid_prices_are_rejected(double price)
        => Assert.Contains(SaleTermsRules.ValidatePrice((decimal)price, 1, 185_000m, 1, negotiable: true),
                           e => e.Field == "Price");

    [Fact]
    public void Price_with_three_decimals_is_rejected()
        => Assert.Contains(SaleTermsRules.ValidatePrice(100.123m, 1, 185_000m, 1, negotiable: true), e => e.Field == "Price");

    [Fact]
    public void Transaction_today_is_valid()
        => Assert.Empty(SaleTermsRules.ValidateTransactionDate(Today, new DateOnly(2027, 3, 1), Today));

    [Fact]
    public void Transaction_on_the_day_of_the_request_is_valid()
        => Assert.Empty(SaleTermsRules.ValidateTransactionDate(new DateOnly(2027, 3, 1), new DateOnly(2027, 3, 1), Today));

    [Fact]
    public void Transaction_before_the_request_is_rejected()
        => Assert.Contains(SaleTermsRules.ValidateTransactionDate(new DateOnly(2027, 2, 28), new DateOnly(2027, 3, 1), Today),
                           e => e.Field == "TransactionDate");

    [Theory]
    [InlineData(1, true)]    // tomorrow: tolerated (user's local date may be ahead of UTC)
    [InlineData(2, false)]   // two days ahead: the future
    public void Future_dates_are_rejected_beyond_the_tolerance(int daysAhead, bool valid)
        => Assert.Equal(valid, SaleTermsRules.ValidateTransactionDate(
                Today.AddDays(daysAhead), new DateOnly(2027, 3, 1), Today).Count == 0);
}