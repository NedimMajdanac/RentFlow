using RentFlow.Application.Modules.Transactions.Common;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Refunds.Common;

public static class RefundRules
{
    public const int MaxReasonLength = 500;

    /// <summary>A refund may be recorded a day ahead (the user's local date can be ahead of the server's UTC date).</summary>
    public const int FutureToleranceDays = 1;

    /// <summary>
    /// Returns null when a payment may be refunded: only a confirmed payment can be, and not a sale that is already
    /// completed (the property has changed hands). Rentals can be refunded in every status (a deposit is returned after the tenancy).
    /// </summary>
    public static string? CanRefund(TransactionStatus paymentStatus, ContractType type, ContractStatus contractStatus)
    {
        if (paymentStatus != TransactionStatus.Completed)
            return "Povrat je moguć samo za potvrđenu uplatu.";

        if (type == ContractType.Sale && contractStatus == ContractStatus.Completed)
            return "Prodaja je završena i nekretnina je prodana, pa se uplate više ne vraćaju.";

        return null;
    }

    public static List<(string Field, string Message)> ValidateAmount(decimal amount)
        => TransactionRules.ValidateAmount(amount);

    /// <summary>The refund cannot be in the future or earlier than the payment it returns.</summary>
    public static List<(string Field, string Message)> ValidateDate(DateOnly date, DateOnly paymentDate, DateOnly today)
    {
        var errors = new List<(string Field, string Message)>();

        if (date > today.AddDays(FutureToleranceDays))
            errors.Add(("RefundDate", "Datum povrata ne može biti u budućnosti."));
        else if (date < paymentDate)
            errors.Add(("RefundDate", "Datum povrata ne može biti prije datuma uplate."));

        return errors;
    }

    public static string? ValidateReason(string? reason)
    {
        if (string.IsNullOrWhiteSpace(reason)) return "Unesite razlog povrata.";
        if (reason.Trim().Length > MaxReasonLength) return $"Najviše {MaxReasonLength} znakova.";
        return null;
    }
}

public static class RefundStatusRules
{
    /// <summary>Only a pending refund can be decided; Completed and Failed are final.</summary>
    public static RefundStatus? Apply(RefundStatus current, TransactionAction action) => (current, action) switch
    {
        (RefundStatus.Pending, TransactionAction.Confirm) => RefundStatus.Completed,
        (RefundStatus.Pending, TransactionAction.Fail) => RefundStatus.Failed,
        _ => null
    };
}