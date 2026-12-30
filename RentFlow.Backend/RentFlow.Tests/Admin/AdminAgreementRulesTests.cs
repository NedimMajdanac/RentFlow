using RentFlow.Application.Modules.Admin.Agreements.Queries.GetAdminAgreements;
using RentFlow.Application.Modules.Admin.Common;
using RentFlow.Domain.Enums;
using Xunit;

public class AdminAgreementRulesTests
{
    [Fact]
    public void Counts_are_merged_per_contract()
    {
        var counts = AdminAgreementRules.ToCounts([(1, 2), (2, 5), (1, 3)]);

        Assert.Equal(5, counts[1]);
        Assert.Equal(5, counts[2]);
    }

    [Fact]
    public void A_contract_without_related_records_has_a_count_of_zero()
    {
        var counts = AdminAgreementRules.ToCounts([(1, 2)]);

        Assert.Equal(2, AdminAgreementRules.CountFor(counts, 1));
        Assert.Equal(0, AdminAgreementRules.CountFor(counts, 99));
    }

    [Fact]
    public void No_grouped_rows_give_no_counts()
        => Assert.Equal(0, AdminAgreementRules.CountFor(AdminAgreementRules.ToCounts([]), 1));
}

public class GetAdminAgreementsQueryValidatorTests
{
    private static bool Valid(GetAdminAgreementsQuery q) => new GetAdminAgreementsQueryValidator().Validate(q).IsValid;
    private static DateOnly D(int day) => new(2027, 3, day);

    [Fact]
    public void An_empty_query_is_valid() => Assert.True(Valid(new GetAdminAgreementsQuery()));

    [Theory]
    [InlineData(1, 10, true)]
    [InlineData(100_000, 50, true)]
    [InlineData(0, 10, false)]
    [InlineData(1, 51, false)]
    [InlineData(100_001, 10, false)]
    public void Paging_is_checked(int page, int size, bool valid)
        => Assert.Equal(valid, Valid(new GetAdminAgreementsQuery { PageNumber = page, PageSize = size }));

    [Fact]
    public void An_unknown_status_is_rejected()
    {
        Assert.False(Valid(new GetAdminAgreementsQuery { Status = (ContractStatus)99 }));
        Assert.True(Valid(new GetAdminAgreementsQuery { Status = ContractStatus.Active }));
    }

    [Fact]
    public void The_end_of_the_period_cannot_be_before_its_start()
    {
        Assert.False(Valid(new GetAdminAgreementsQuery { From = D(10), To = D(9) }));
        Assert.True(Valid(new GetAdminAgreementsQuery { From = D(10), To = D(10) }));
        Assert.True(Valid(new GetAdminAgreementsQuery { From = D(10) }));
        Assert.True(Valid(new GetAdminAgreementsQuery { To = D(10) }));
    }

    [Theory]
    [InlineData(0, false)]
    [InlineData(-1, false)]
    [InlineData(7, true)]
    public void The_agreement_filter_needs_a_positive_id(int id, bool valid)
        => Assert.Equal(valid, Valid(new GetAdminAgreementsQuery { ContractId = id }));
}

public class AgreementDocumentNumberTests
{
    [Fact]
    public void The_number_shows_whether_it_is_a_rental_or_a_sale()
    {
        var rental = new GetAdminAgreementsQueryDto
        {
            Id = 123,
            ContractType = ContractType.Rent,
            Status = ContractStatus.Active,
            StartDate = new DateOnly(2027, 4, 1),
            EndDate = null,
            CompletedOn = null,
            Amount = 1,
            CurrencyCode = "BAM",
            Deposit = null,
            PropertyId = 1,
            PropertyTitle = "x",
            CityName = "x",
            FirstPartyId = 1,
            FirstPartyName = "x",
            SecondPartyId = 2,
            SecondPartyName = "y",
            CreatedAtUtc = DateTime.UtcNow,
            PaymentCount = 0,
            RefundCount = 0
        };

        Assert.Equal("RF-N-000123", rental.DocumentNumber);
    }
}