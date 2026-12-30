using RentFlow.Application.Modules.Admin.Common;
using RentFlow.Application.Modules.Admin.Listings.Commands.AdminChangeListingStatus;
using RentFlow.Application.Modules.Admin.Listings.Queries.GetAdminListings;
using RentFlow.Application.Modules.Admin.Requests.Commands.AdminChangeRequestStatus;
using RentFlow.Application.Modules.Admin.Requests.Queries.GetAdminRequests;
using RentFlow.Application.Modules.Listings.Common;
using RentFlow.Application.Modules.Requests.Common;
using RentFlow.Domain.Enums;
using Xunit;

public class AdminPagingTests
{
    [Theory]
    [InlineData(1, 10, 0)]
    [InlineData(3, 25, 50)]
    public void Skip_is_the_number_of_rows_on_the_earlier_pages(int page, int size, int expected)
        => Assert.Equal(expected, AdminPaging.Skip(page, size));

    [Fact]
    public void Skip_does_not_overflow()
    {
        Assert.Equal(int.MaxValue, AdminPaging.Skip(int.MaxValue, int.MaxValue));
        Assert.Equal(0, AdminPaging.Skip(-5, 10));
    }
}

public class AdminListingRulesTests
{
    [Theory]
    [InlineData(ListingAction.Unpublish, true)]
    [InlineData(ListingAction.Close, true)]
    [InlineData(ListingAction.Publish, false)]
    [InlineData(ListingAction.Reopen, false)]
    public void An_admin_may_only_withdraw_or_close_a_listing(ListingAction action, bool permitted)
        => Assert.Equal(permitted, AdminListingRules.IsPermitted(action));

    [Fact]
    public void An_active_listing_can_be_withdrawn_and_closed()
    {
        Assert.True(AdminListingRules.CanUnpublish(ListingStatus.Active));
        Assert.True(AdminListingRules.CanClose(ListingStatus.Active));
    }

    [Fact]
    public void A_sold_listing_can_not_be_changed()
    {
        Assert.False(AdminListingRules.CanUnpublish(ListingStatus.Sold));
        Assert.False(AdminListingRules.CanClose(ListingStatus.Sold));
    }

    [Fact]
    public void A_draft_is_not_withdrawn_because_it_is_not_published()
        => Assert.False(AdminListingRules.CanUnpublish(ListingStatus.Draft));
}

public class AdminRequestRulesTests
{
    [Theory]
    [InlineData(RequestAction.Reject, true)]
    [InlineData(RequestAction.Cancel, true)]
    [InlineData(RequestAction.Accept, false)]
    public void An_admin_may_only_reject_or_cancel_a_request(RequestAction action, bool permitted)
        => Assert.Equal(permitted, AdminRequestRules.IsPermitted(action));

    [Fact]
    public void A_pending_request_of_somebody_else_can_be_rejected()
        => Assert.True(AdminRequestRules.CanReject(RequestStatus.Pending, requesterId: 5, isAdmin: false));

    [Fact]
    public void An_admin_can_not_reject_their_own_request()
        => Assert.False(AdminRequestRules.CanReject(RequestStatus.Pending, requesterId: 1, isAdmin: true));

    [Theory]
    [InlineData(RequestStatus.Accepted)]
    [InlineData(RequestStatus.Rejected)]
    [InlineData(RequestStatus.Cancelled)]
    public void Only_a_pending_request_can_be_rejected(RequestStatus status)
        => Assert.False(AdminRequestRules.CanReject(status, requesterId: 5, isAdmin: false));

    [Fact]
    public void A_pending_request_can_be_cancelled()
        => Assert.True(AdminRequestRules.CanCancel(RequestStatus.Pending, ListingStatus.Active, null));

    [Theory]
    [InlineData(RequestStatus.Rejected)]
    [InlineData(RequestStatus.Cancelled)]
    public void A_finished_request_can_not_be_cancelled(RequestStatus status)
        => Assert.False(AdminRequestRules.CanCancel(status, ListingStatus.Active, null));
}

public class AdminValidatorsTests
{
    [Theory]
    [InlineData(1, 10, true)]
    [InlineData(100_000, 50, true)]
    [InlineData(0, 10, false)]
    [InlineData(1, 51, false)]
    [InlineData(100_001, 10, false)]
    public void Listing_paging_is_checked(int page, int size, bool valid)
        => Assert.Equal(valid, new GetAdminListingsQueryValidator().Validate(new GetAdminListingsQuery { PageNumber = page, PageSize = size }).IsValid);

    [Fact]
    public void An_unknown_status_filter_is_rejected()
    {
        Assert.False(new GetAdminListingsQueryValidator().Validate(new GetAdminListingsQuery { Status = (ListingStatus)99 }).IsValid);
        Assert.False(new GetAdminRequestsQueryValidator().Validate(new GetAdminRequestsQuery { Status = (RequestStatus)99 }).IsValid);
        Assert.True(new GetAdminRequestsQueryValidator().Validate(new GetAdminRequestsQuery { Status = RequestStatus.Pending }).IsValid);
    }

    [Theory]
    [InlineData(ListingAction.Unpublish, true)]
    [InlineData(ListingAction.Close, true)]
    [InlineData(ListingAction.Publish, false)]
    [InlineData(ListingAction.Reopen, false)]
    public void Only_permitted_listing_actions_pass(ListingAction action, bool valid)
        => Assert.Equal(valid, new AdminChangeListingStatusCommandValidator().Validate(new AdminChangeListingStatusCommand(1, action)).IsValid);

    [Theory]
    [InlineData(RequestAction.Reject, true)]
    [InlineData(RequestAction.Cancel, true)]
    [InlineData(RequestAction.Accept, false)]
    public void Only_permitted_request_actions_pass(RequestAction action, bool valid)
        => Assert.Equal(valid, new AdminChangeRequestStatusCommandValidator().Validate(new AdminChangeRequestStatusCommand(1, action)).IsValid);

    [Fact]
    public void A_too_long_note_is_rejected()
        => Assert.False(new AdminChangeRequestStatusCommandValidator()
            .Validate(new AdminChangeRequestStatusCommand(1, RequestAction.Reject, new string('x', 1001))).IsValid);
}