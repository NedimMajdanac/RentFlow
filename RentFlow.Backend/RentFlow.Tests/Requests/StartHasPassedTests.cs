using RentFlow.Application.Modules.Contracts.Common;
using RentFlow.Application.Modules.Requests.Common;
using RentFlow.Domain.Enums;

public class StartHasPassedTests
{
    private static readonly DateOnly Today = new(2027, 3, 10);

    [Theory]
    [InlineData(2027, 3, 9, true)]    // yesterday
    [InlineData(2027, 3, 10, false)]  // starting today is still fine
    [InlineData(2027, 3, 11, false)]
    public void Rental_start_is_compared_with_today(int y, int m, int d, bool expected)
        => Assert.Equal(expected, RequestPeriodRules.StartHasPassed(ListingType.Rent, new DateOnly(y, m, d), Today));

    [Fact]
    public void A_purchase_request_has_no_period_so_it_never_expires()
        => Assert.False(RequestPeriodRules.StartHasPassed(ListingType.Sale, new DateOnly(2020, 1, 1), Today));

    [Fact]
    public void Missing_start_date_is_not_treated_as_passed()
        => Assert.False(RequestPeriodRules.StartHasPassed(ListingType.Rent, null, Today));
}

public class ContractTypesTests
{
    [Fact]
    public void Contract_type_follows_the_listing_type()
    {
        Assert.Equal(ContractType.Rent, ContractTypes.For(ListingType.Rent));
        Assert.Equal(ContractType.Sale, ContractTypes.For(ListingType.Sale));
    }
}