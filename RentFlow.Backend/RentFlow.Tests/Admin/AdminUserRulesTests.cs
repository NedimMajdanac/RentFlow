using RentFlow.Application.Modules.Admin.Common;
using RentFlow.Application.Modules.Admin.Users.Queries.GetUsers;
using Xunit;

public class AdminUserRulesTests
{
    [Theory]
    [InlineData(1, 10, 0)]
    [InlineData(2, 10, 10)]
    [InlineData(3, 25, 50)]
    public void Skip_is_the_number_of_users_on_the_earlier_pages(int page, int size, int expected)
        => Assert.Equal(expected, AdminUserRules.Skip(page, size));

    [Fact]
    public void Skip_does_not_overflow_for_the_largest_allowed_page()
        => Assert.Equal(4_999_950, AdminUserRules.Skip(AdminUserRules.MaxPageNumber, AdminUserRules.MaxPageSize));

    [Fact]
    public void Skip_does_not_overflow_for_nonsense_input()
    {
        Assert.Equal(int.MaxValue, AdminUserRules.Skip(int.MaxValue, int.MaxValue));
        Assert.Equal(0, AdminUserRules.Skip(0, 10));
        Assert.Equal(0, AdminUserRules.Skip(-5, 10));
    }

    [Theory]
    [InlineData("Amir", "Hadžić", "Amir Hadžić")]
    [InlineData("Amir", "", "Amir")]
    [InlineData("", "Hadžić", "Hadžić")]
    [InlineData(null, null, "")]
    public void The_full_name_has_no_stray_spaces(string? first, string? last, string expected)
        => Assert.Equal(expected, AdminUserRules.FullName(first, last));

    [Theory]
    [InlineData(null, null)]
    [InlineData("", null)]
    [InlineData("   ", null)]
    [InlineData(" Zenica ", "Zenica")]
    public void A_city_that_was_not_entered_is_null(string? city, string? expected)
        => Assert.Equal(expected, AdminUserRules.CityOrNull(city));
}

public class GetUsersQueryValidatorTests
{
    private static bool Valid(int page, int size)
        => new GetUsersQueryValidator().Validate(new GetUsersQuery { PageNumber = page, PageSize = size }).IsValid;

    [Theory]
    [InlineData(1, 10)]
    [InlineData(1, 1)]
    [InlineData(1, 50)]
    [InlineData(100_000, 50)]
    public void Valid_paging_is_accepted(int page, int size) => Assert.True(Valid(page, size));

    [Theory]
    [InlineData(0, 10)]
    [InlineData(-1, 10)]
    [InlineData(100_001, 10)]
    [InlineData(1, 0)]
    [InlineData(1, 51)]
    [InlineData(int.MaxValue, 50)]
    public void Invalid_paging_is_rejected(int page, int size) => Assert.False(Valid(page, size));
}