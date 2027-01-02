using System;
using System.Collections.Generic;
using System.Text;

namespace RentFlow.Domain.Enums
{
    public enum ActivityType
    {
        // account
        UserRegistered, UserLoggedIn, PasswordChanged, SignedOutEverywhere,
        // properties and listings
        PropertyCreated, PropertyUpdated, PropertyDeleted,
        ListingCreated, ListingUpdated, ListingDeleted, ListingPublished, ListingUnpublished, ListingClosed, ListingReopened,
        // requests
        RequestCreated, RequestAccepted, RequestRejected, RequestCancelled,
        // contracts and sales
        ContractCreated, ContractActivated, ContractCompleted, ContractTerminated, SaleCompleted,
        // money
        PaymentRecorded, PaymentConfirmed, PaymentRejected, PaymentCurrencyChanged,
        RefundRecorded, RefundConfirmed, RefundRejected
    }
}
