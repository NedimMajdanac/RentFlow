using RentFlow.Application.Modules.Requests.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Admin.Common;

public static class AdminRequestRules
{
    /// <summary>
    /// The only things an administrator may do with a request. Accepting is the decision of the owner of the property,
    /// so it is not on the list.
    /// </summary>
    public static bool IsPermitted(RequestAction action) => action is RequestAction.Reject or RequestAction.Cancel;

    /// <summary>A pending request can be rejected, but nobody decides on their own request (not even an admin).</summary>
    public static bool CanReject(RequestStatus status, int requesterId, bool isAdmin)
        => !isAdmin && RequestStatusRules.Apply(status, RequestAction.Reject) is not null;

    public static bool CanCancel(RequestStatus status, ListingStatus listingStatus, ContractStatus? liveContract)
        => RequestStatusRules.CanBeCancelled(status, listingStatus, liveContract);
}