using RentFlow.Application.Modules.Contracts.Common;
using Xunit;

public class ContractTermsRulesTests
{
    private static readonly DateOnly Today = new(2027, 3, 10);
    private static DateOnly D(int month, int day) => new(2027, month, day);

    [Fact]
    public void Valid_terms_have_no_errors()
        => Assert.Empty(ContractTermsRules.Validate(D(4, 1), D(10, 1), 650m, 650m, Today));

    [Fact]
    public void Start_today_is_allowed()
        => Assert.Empty(ContractTermsRules.Validate(Today, D(6, 10), 500m, null, Today));

    [Fact]
    public void Start_in_the_past_is_rejected()
        => Assert.Contains(ContractTermsRules.Validate(D(3, 9), D(6, 1), 500m, null, Today), e => e.Field == "StartDate");

    [Theory]
    [InlineData(4, 1, 4, 1)]   // same day
    [InlineData(4, 10, 4, 1)]  // end before start
    public void End_must_be_after_start(int sm, int sd, int em, int ed)
        => Assert.Contains(ContractTermsRules.Validate(D(sm, sd), D(em, ed), 500m, null, Today), e => e.Field == "EndDate");

    [Theory]
    [InlineData(6, false)]   // shorter than a week
    [InlineData(7, true)]    // exactly a week
    public void Rental_must_last_at_least_a_week(int days, bool valid)
    {
        var start = D(4, 1);
        var errors = ContractTermsRules.Validate(start, start.AddDays(days), 500m, null, Today);
        Assert.Equal(valid, !errors.Any(e => e.Field == "EndDate"));
    }

    [Fact]
    public void Rental_longer_than_ten_years_is_rejected()
        => Assert.Contains(ContractTermsRules.Validate(D(4, 1), D(4, 1).AddYears(11), 500m, null, Today), e => e.Field == "EndDate");

    [Theory]
    [InlineData(0)]
    [InlineData(-5)]
    [InlineData(100_000_001)]
    public void Invalid_amounts_are_rejected(double amount)
        => Assert.Contains(ContractTermsRules.Validate(D(4, 1), D(10, 1), (decimal)amount, null, Today), e => e.Field == "Amount");

    [Fact]
    public void Amount_with_three_decimals_is_rejected()
        => Assert.Contains(ContractTermsRules.Validate(D(4, 1), D(10, 1), 650.123m, null, Today), e => e.Field == "Amount");

    [Fact]
    public void Deposit_cannot_be_negative_or_above_twelve_rents()
    {
        Assert.Contains(ContractTermsRules.Validate(D(4, 1), D(10, 1), 500m, -1m, Today), e => e.Field == "Deposit");
        Assert.Contains(ContractTermsRules.Validate(D(4, 1), D(10, 1), 500m, 6001m, Today), e => e.Field == "Deposit");
        Assert.Empty(ContractTermsRules.Validate(D(4, 1), D(10, 1), 500m, 6000m, Today));   // exactly 12 rents
    }

    [Fact]
    public void Missing_deposit_is_fine()
        => Assert.Empty(ContractTermsRules.Validate(D(4, 1), D(10, 1), 500m, null, Today));

    [Theory]
    [InlineData(2027, 4, 1, 2027, 10, 1, 6)]    // exactly six months
    [InlineData(2027, 4, 1, 2027, 10, 15, 7)]   // a started month counts
    [InlineData(2027, 4, 1, 2027, 4, 8, 1)]     // at least one month
    public void Months_rounds_up(int sy, int sm, int sd, int ey, int em, int ed, int expected)
        => Assert.Equal(expected, ContractTermsRules.Months(new DateOnly(sy, sm, sd), new DateOnly(ey, em, ed)));
}