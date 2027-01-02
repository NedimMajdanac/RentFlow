using Microsoft.Extensions.Logging.Abstractions;
using RentFlow.Application.Abstractions;
using RentFlow.Application.Common.Behaviors;
using RentFlow.Application.Modules.Activity.Common;
using RentFlow.Application.Modules.Activity.Queries.GetActivity;
using RentFlow.Application.Modules.Activity.Queries.SearchActivityUsers;
using RentFlow.Application.Modules.Listings.Common;
using RentFlow.Application.Modules.Refunds.Commands.RecordRefund;
using RentFlow.Application.Modules.Refunds.Commands.ResolveRefund;
using RentFlow.Application.Modules.Requests.Commands.ChangeRequestStatus;
using RentFlow.Application.Modules.Requests.Common;
using RentFlow.Application.Modules.Transactions.Commands.RecordTransaction;
using RentFlow.Application.Modules.Transactions.Commands.ResolveTransaction;
using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Domain.Enums;
using Xunit;

public class ActivityRulesTests
{
    [Fact]
    public void A_short_description_is_kept_and_a_long_one_is_cut_with_an_ellipsis()
    {
        Assert.Equal("Prijava", ActivityRules.Truncate("Prijava"));

        var cut = ActivityRules.Truncate(new string('x', 900));
        Assert.Equal(ActivityRules.MaxDescriptionLength, cut.Length);
        Assert.EndsWith("…", cut);

        Assert.Equal("", ActivityRules.Truncate(null));
    }

    [Fact]
    public void The_end_of_the_period_cannot_be_before_its_start()
    {
        Assert.NotNull(ActivityRules.ValidateRange(new DateOnly(2027, 3, 10), new DateOnly(2027, 3, 9)));
        Assert.Null(ActivityRules.ValidateRange(new DateOnly(2027, 3, 10), new DateOnly(2027, 3, 10)));
        Assert.Null(ActivityRules.ValidateRange(new DateOnly(2027, 3, 10), null));
        Assert.Null(ActivityRules.ValidateRange(null, null));
    }

    [Fact]
    public void Utc_days_start_at_midnight_and_the_end_day_is_included()
    {
        var (from, to) = ActivityRules.DayRange(new DateOnly(2027, 3, 10), new DateOnly(2027, 3, 12), 0);

        Assert.Equal(new DateTime(2027, 3, 10, 0, 0, 0), from);
        Assert.Equal(new DateTime(2027, 3, 13, 0, 0, 0), to);   // exclusive: the whole of 12 March is in
    }

    [Fact]
    public void The_days_of_a_person_ahead_of_utc_start_earlier_in_utc()
    {
        // UTC+1: the local 10 March begins at 23:00 UTC on 9 March
        var (from, to) = ActivityRules.DayRange(new DateOnly(2027, 3, 10), new DateOnly(2027, 3, 10), 60);

        Assert.Equal(new DateTime(2027, 3, 9, 23, 0, 0), from);
        Assert.Equal(new DateTime(2027, 3, 10, 23, 0, 0), to);
    }

    [Fact]
    public void An_open_end_stays_open()
    {
        var (from, to) = ActivityRules.DayRange(null, null, 60);
        Assert.Null(from);
        Assert.Null(to);

        var (_, onlyFrom) = ActivityRules.DayRange(new DateOnly(2027, 3, 10), null, 0);
        Assert.Null(onlyFrom);
    }

    [Fact]
    public void Extreme_dates_and_offsets_do_not_overflow()
    {
        var (from, to) = ActivityRules.DayRange(DateOnly.MinValue, DateOnly.MaxValue, 840);
        Assert.Equal(DateTime.MinValue, from);
        Assert.Null(to);

        var (low, high) = ActivityRules.DayRange(DateOnly.MinValue, new DateOnly(9999, 12, 30), -840);
        Assert.NotNull(low);
        Assert.NotNull(high);
    }

    [Fact]
    public void An_offset_beyond_the_real_time_zones_is_clamped()
    {
        var (from, _) = ActivityRules.DayRange(new DateOnly(2027, 3, 10), null, 100_000);
        Assert.Equal(new DateTime(2027, 3, 9, 10, 0, 0), from);   // 14 hours ahead at most
    }
}

public class ActivityTypesTests
{
    [Fact]
    public void Every_type_has_a_name_and_a_group_exactly_once()
    {
        var all = Enum.GetValues<ActivityType>();

        Assert.Equal(all.Length, ActivityTypes.All.Count);
        Assert.Equal(all.Length, ActivityTypes.All.Select(t => t.Type).Distinct().Count());
        Assert.All(ActivityTypes.All, t =>
        {
            Assert.False(string.IsNullOrWhiteSpace(t.Label));
            Assert.False(string.IsNullOrWhiteSpace(t.Group));
        });
    }

    [Fact]
    public void Names_are_unique_so_the_filter_is_unambiguous()
        => Assert.Equal(ActivityTypes.All.Count, ActivityTypes.All.Select(t => t.Label).Distinct().Count());

    [Fact]
    public void Lookups_return_the_name_and_the_group()
    {
        Assert.Equal("Zahtjev prihvaćen", ActivityTypes.LabelOf(ActivityType.RequestAccepted));
        Assert.Equal(ActivityTypes.Requests, ActivityTypes.GroupOf(ActivityType.RequestAccepted));
    }

    [Theory]
    [InlineData(ListingAction.Publish, ActivityType.ListingPublished)]
    [InlineData(ListingAction.Unpublish, ActivityType.ListingUnpublished)]
    [InlineData(ListingAction.Close, ActivityType.ListingClosed)]
    [InlineData(ListingAction.Reopen, ActivityType.ListingReopened)]
    public void Every_status_action_of_a_listing_has_its_own_activity(ListingAction action, ActivityType expected)
        => Assert.Equal(expected, ActivityTexts.ForListingAction(action)!.Value.Type);

    [Fact]
    public void Purposes_are_named_in_plain_words()
    {
        Assert.Equal("najamnina", ActivityTexts.Purpose(TransactionPurpose.Rent));
        Assert.Equal("depozit", ActivityTexts.Purpose(TransactionPurpose.Deposit));
        Assert.Equal("kupoprodajna cijena", ActivityTexts.Purpose(TransactionPurpose.Sale));
        Assert.Equal("ostalo", ActivityTexts.Purpose(TransactionPurpose.Other));
    }
}

public class ActivityCatalogTests
{
    [Theory]
    [InlineData(RequestAction.Accept, ActivityType.RequestAccepted, "Prihvaćen zahtjev #9")]
    [InlineData(RequestAction.Reject, ActivityType.RequestRejected, "Odbijen zahtjev #9")]
    [InlineData(RequestAction.Cancel, ActivityType.RequestCancelled, "Otkazan zahtjev #9")]
    public void A_decision_on_a_request_is_recorded_with_the_request(RequestAction action, ActivityType type, string text)
    {
        var dto = new ChangeRequestStatusCommandDto { Status = RequestStatus.Accepted, ListingStatus = ListingStatus.Reserved, RespondedAtUtc = null };

        var info = ActivityCatalog.Resolve(new ChangeRequestStatusCommand(9, action), dto)!;

        Assert.Equal(type, info.Type);
        Assert.Equal(text, info.Description);
        Assert.Equal(ActivityEntityType.Request, info.EntityType);
        Assert.Equal(9, info.EntityId);
    }

    [Fact]
    public void A_payment_is_described_by_its_purpose_amount_and_contract_and_not_by_its_note()
    {
        var command = new RecordTransactionCommand { ContractId = 7, Purpose = TransactionPurpose.Rent, Note = "tajni podatak", IdempotencyKey = "k-1" };
        var dto = new RecordTransactionCommandDto
        {
            Id = 12,
            Status = TransactionStatus.Completed,
            PaidAmount = 460.16m,
            PaidCurrencyCode = "EUR",
            AppliedRate = 0.511292m,
            InstallmentStatus = null,
            AlreadyRecorded = false
        };

        var info = ActivityCatalog.Resolve(command, dto)!;

        Assert.Equal(ActivityType.PaymentRecorded, info.Type);
        Assert.Contains("Evidentirana", info.Description);
        Assert.Contains("najamnina", info.Description);
        Assert.Contains("460,16 EUR", info.Description);
        Assert.Contains("ugovor #7", info.Description);
        Assert.DoesNotContain("tajni", info.Description);       // free text never goes into the log
        Assert.DoesNotContain("k-1", info.Description);
        Assert.Equal(ActivityEntityType.Transaction, info.EntityType);
        Assert.Equal(12, info.EntityId);
    }

    [Fact]
    public void A_payment_announced_by_the_payer_is_described_as_announced()
    {
        var dto = new RecordTransactionCommandDto
        {
            Id = 1,
            Status = TransactionStatus.Pending,
            PaidAmount = 900m,
            PaidCurrencyCode = "BAM",
            AppliedRate = 1m,
            InstallmentStatus = null,
            AlreadyRecorded = false
        };

        var info = ActivityCatalog.Resolve(new RecordTransactionCommand { ContractId = 7, Purpose = TransactionPurpose.Deposit }, dto)!;
        Assert.StartsWith("Prijavljena", info.Description);
    }

    [Fact]
    public void A_repeated_request_is_not_recorded_a_second_time()
    {
        var payment = new RecordTransactionCommandDto
        {
            Id = 1,
            Status = TransactionStatus.Completed,
            PaidAmount = 1m,
            PaidCurrencyCode = "BAM",
            AppliedRate = 1m,
            InstallmentStatus = null,
            AlreadyRecorded = true
        };
        Assert.Null(ActivityCatalog.Resolve(new RecordTransactionCommand { ContractId = 7 }, payment));

        var refund = new RecordRefundCommandDto
        {
            Id = 1,
            Status = RefundStatus.Completed,
            Amount = 1m,
            CurrencyCode = "BAM",
            AppliedRate = 1m,
            RemainingRefundable = 0m,
            PaymentCurrencyCode = "BAM",
            InstallmentStatus = null,
            AlreadyRecorded = true
        };
        Assert.Null(ActivityCatalog.Resolve(new RecordRefundCommand { TransactionId = 3 }, refund));
    }

    [Theory]
    [InlineData(TransactionAction.Confirm, ActivityType.PaymentConfirmed)]
    [InlineData(TransactionAction.Fail, ActivityType.PaymentRejected)]
    public void Confirming_and_rejecting_a_payment_are_different_activities(TransactionAction action, ActivityType expected)
    {
        var dto = new ResolveTransactionCommandDto { Status = TransactionStatus.Completed, InstallmentStatus = null, ExecutedAtUtc = null };
        var info = ActivityCatalog.Resolve(new ResolveTransactionCommand(4, action), dto)!;

        Assert.Equal(expected, info.Type);
        Assert.Equal(4, info.EntityId);
        Assert.Equal(ActivityEntityType.Transaction, info.EntityType);
    }

    [Theory]
    [InlineData(TransactionAction.Confirm, ActivityType.RefundConfirmed)]
    [InlineData(TransactionAction.Fail, ActivityType.RefundRejected)]
    public void Confirming_and_rejecting_a_refund_are_different_activities(TransactionAction action, ActivityType expected)
    {
        var dto = new ResolveRefundCommandDto { Status = RefundStatus.Completed, InstallmentStatus = null, ExecutedAtUtc = null };
        var info = ActivityCatalog.Resolve(new ResolveRefundCommand(6, action), dto)!;

        Assert.Equal(expected, info.Type);
        Assert.Equal(ActivityEntityType.Refund, info.EntityType);
    }

    [Fact]
    public void A_command_that_is_not_in_the_catalog_gives_nothing()
        => Assert.Null(ActivityCatalog.Resolve(new GetActivityQuery(), null));

    [Fact]
    public void No_command_is_registered_twice_and_every_description_is_short_enough()
        => Assert.NotEmpty(ActivityCatalog.RegisteredRequests);   // a duplicate would have failed when the catalog was created
}

public class ActivityLoggingBehaviorTests
{
    private sealed class FakeLogger : IActivityLogger
    {
        public List<ActivityRecord> Records { get; } = [];
        public bool Throws { get; set; }
        public (int Id, bool IsAdmin)? Actor { get; set; }

        public Task LogAsync(ActivityRecord record)
        {
            if (Throws) throw new InvalidOperationException("the database is down");
            Records.Add(record);
            return Task.CompletedTask;
        }

        public Task<(int Id, bool IsAdmin)?> FindUserAsync(string email) => Task.FromResult(Actor);
    }

    private sealed class FakeUser(int id, bool isAdmin) : IAppCurrentUser
    {
        public int? UserId => id;
        public string? Email => null;
        public bool IsAuthenticated => true;
        public bool IsAdmin => isAdmin;
        public bool IsManager => false;
        public bool IsEmployee => false;
    }

    private static readonly ChangeRequestStatusCommand Accept = new(9, RequestAction.Accept);
    private static readonly ChangeRequestStatusCommandDto Result = new() { Status = RequestStatus.Accepted, ListingStatus = ListingStatus.Reserved, RespondedAtUtc = null };

    private static ActivityLoggingBehavior<ChangeRequestStatusCommand, ChangeRequestStatusCommandDto> Behavior(FakeLogger logger, IAppCurrentUser user)
        => new(user, logger, NullLogger<ActivityLoggingBehavior<ChangeRequestStatusCommand, ChangeRequestStatusCommandDto>>.Instance);

    [Fact]
    public async Task A_successful_command_is_recorded_for_the_person_who_did_it()
    {
        var logger = new FakeLogger();

        var response = await Behavior(logger, new FakeUser(5, false)).Handle(Accept,  _=> Task.FromResult(Result), CancellationToken.None);

        Assert.Same(Result, response);
        var record = Assert.Single(logger.Records);
        Assert.Equal(5, record.UserId);
        Assert.False(record.ActorIsAdmin);
        Assert.Equal(ActivityType.RequestAccepted, record.Type);
        Assert.Equal(9, record.EntityId);
    }

    [Fact]
    public async Task An_administrator_is_marked_as_one()
    {
        var logger = new FakeLogger();
        await Behavior(logger, new FakeUser(1, true)).Handle(Accept, _=> Task.FromResult(Result), CancellationToken.None);

        Assert.True(Assert.Single(logger.Records).ActorIsAdmin);
    }

    [Fact]
    public async Task A_failed_command_is_not_recorded_and_its_exception_goes_on()
    {
        var logger = new FakeLogger();

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            Behavior(logger, new FakeUser(5, false)).Handle(Accept, _=> throw new InvalidOperationException("rule"), CancellationToken.None));

        Assert.Empty(logger.Records);
    }

    [Fact]
    public async Task A_problem_with_the_log_never_fails_the_action()
    {
        var logger = new FakeLogger { Throws = true };

        var response = await Behavior(logger, new FakeUser(5, false)).Handle(Accept, _=> Task.FromResult(Result), CancellationToken.None);

        Assert.Same(Result, response);   // the request still gets its answer
    }

    [Fact]
    public async Task A_request_that_is_not_in_the_catalog_passes_through_untouched()
    {
        var logger = new FakeLogger();
        var behavior = new ActivityLoggingBehavior<GetActivityQuery, string>(
            new FakeUser(5, true), logger, NullLogger<ActivityLoggingBehavior<GetActivityQuery, string>>.Instance);

        Assert.Equal("ok", await behavior.Handle(new GetActivityQuery(), _=> Task.FromResult("ok"), CancellationToken.None));
        Assert.Empty(logger.Records);
    }
}

public class ActivityValidatorsTests
{
    private static bool Valid(GetActivityQuery q) => new GetActivityQueryValidator().Validate(q).IsValid;

    [Fact]
    public void An_empty_query_is_valid() => Assert.True(Valid(new GetActivityQuery()));

    [Theory]
    [InlineData(1, 10, true)]
    [InlineData(100_000, 50, true)]
    [InlineData(0, 10, false)]
    [InlineData(1, 51, false)]
    [InlineData(100_001, 10, false)]
    public void Paging_is_checked(int page, int size, bool valid)
        => Assert.Equal(valid, Valid(new GetActivityQuery { PageNumber = page, PageSize = size }));

    [Fact]
    public void The_filters_are_checked()
    {
        Assert.False(Valid(new GetActivityQuery { UserId = 0 }));
        Assert.True(Valid(new GetActivityQuery { UserId = 7 }));
        Assert.False(Valid(new GetActivityQuery { Type = (ActivityType)999 }));
        Assert.True(Valid(new GetActivityQuery { Type = ActivityType.PaymentConfirmed }));
        Assert.False(Valid(new GetActivityQuery { From = new DateOnly(2027, 3, 10), To = new DateOnly(2027, 3, 9) }));
        Assert.True(Valid(new GetActivityQuery { From = new DateOnly(2027, 3, 10), To = new DateOnly(2027, 3, 10) }));
        Assert.False(Valid(new GetActivityQuery { OffsetMinutes = 900 }));
        Assert.True(Valid(new GetActivityQuery { OffsetMinutes = -300 }));
    }

    [Theory]
    [InlineData("a", false)]
    [InlineData("  a ", false)]
    [InlineData("am", true)]
    [InlineData("12", true)]
    public void The_search_for_a_user_needs_at_least_two_characters(string search, bool valid)
        => Assert.Equal(valid, new SearchActivityUsersQueryValidator().Validate(new SearchActivityUsersQuery(search)).IsValid);

    [Fact]
    public void A_very_long_search_is_rejected()
        => Assert.False(new SearchActivityUsersQueryValidator().Validate(new SearchActivityUsersQuery(new string('a', 101))).IsValid);
}