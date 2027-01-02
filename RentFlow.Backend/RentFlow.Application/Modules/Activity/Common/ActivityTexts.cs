using RentFlow.Application.Modules.Listings.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Activity.Common;

/// <summary>The words of the descriptions. Only ids, amounts and kinds: never free text, emails or passwords.</summary>
public static class ActivityTexts
{
    public static string Purpose(TransactionPurpose purpose) => purpose switch
    {
        TransactionPurpose.Rent => "najamnina",
        TransactionPurpose.Deposit => "depozit",
        TransactionPurpose.Sale => "kupoprodajna cijena",
        _ => "ostalo"
    };

    /// <summary>What a status change of a listing is called, or null for an action that is not recorded.</summary>
    public static (ActivityType Type, string Verb)? ForListingAction(ListingAction action) => action switch
    {
        ListingAction.Publish => (ActivityType.ListingPublished, "objavljen"),
        ListingAction.Unpublish => (ActivityType.ListingUnpublished, "povučen"),
        ListingAction.Close => (ActivityType.ListingClosed, "zatvoren"),
        ListingAction.Reopen => (ActivityType.ListingReopened, "ponovo otvoren"),
        _ => null
    };
}