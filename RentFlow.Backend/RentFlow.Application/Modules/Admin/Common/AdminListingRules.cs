using RentFlow.Application.Modules.Listings.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Admin.Common;

public static class AdminListingRules
{
    /// <summary>The only things an administrator may do with somebody else's listing.</summary>
    public static bool IsPermitted(ListingAction action) => action is ListingAction.Unpublish or ListingAction.Close;

    // The status rules are the ones the owner's actions use; they are not repeated here.
    // TODO(starter): ListingStatusRules.Apply(status, action) returns the next status or null; ListingAction value names
    public static bool CanUnpublish(ListingStatus status) => ListingStatusRules.Apply(status, ListingAction.Unpublish) is not null;
    public static bool CanClose(ListingStatus status) => ListingStatusRules.Apply(status, ListingAction.Close) is not null;
}