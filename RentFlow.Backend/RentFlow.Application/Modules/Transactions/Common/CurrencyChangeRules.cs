using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Transactions.Common;

public static class CurrencyChangeRules
{
    /// <summary>Only a pending payment can change its currency: once it is completed or rejected it is history.</summary>
    public static string? CanChange(TransactionStatus status) => status == TransactionStatus.Pending
        ? null
        : "Valuta se može mijenjati samo dok je uplata na čekanju.";

    /// <summary>Choosing the currency that is already selected is not a change.</summary>
    public static string? ValidateSelection(int currentCurrencyId, int newCurrencyId) => currentCurrencyId == newCurrencyId
        ? "Odabrana valuta je već odabrana za ovu uplatu."
        : null;

    public static string? ValidateNote(string? note)
        => note is { Length: > TransactionRules.MaxNoteLength } ? $"Najviše {TransactionRules.MaxNoteLength} znakova." : null;
}

public static class PaymentReview
{
    /// <summary>
    /// True when what the person reviewed is still what is going to be saved. A value that was not sent is not checked
    /// (older clients), a value that was sent must be exactly the same.
    /// </summary>
    public static bool Matches(decimal? expectedAmount, int? expectedCurrencyId, decimal actualAmount, int actualCurrencyId)
        => (expectedAmount is null || expectedAmount == actualAmount)
           && (expectedCurrencyId is null || expectedCurrencyId == actualCurrencyId);
}