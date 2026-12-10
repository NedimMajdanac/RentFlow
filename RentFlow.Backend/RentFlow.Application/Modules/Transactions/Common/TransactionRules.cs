using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Transactions.Common;

public enum TransactionAction { Confirm, Fail }

public static class TransactionRules
{
    public const decimal MaxAmount = 100_000_000m;
    public const int MaxNoteLength = 500;

    /// <summary>A payment may be recorded a day ahead (the user's local date can be ahead of the server's UTC date).</summary>
    public const int FutureToleranceDays = 1;

    /// <summary>Returns null when this kind of payment may be recorded for a contract of this type and status.</summary>
    public static string? CanRecord(TransactionPurpose purpose, ContractType type, ContractStatus status)
    {
        var fits = purpose switch
        {
            TransactionPurpose.Rent or TransactionPurpose.Deposit => type == ContractType.Rent,
            TransactionPurpose.Sale => type == ContractType.Sale,
            _ => true
        };
        if (!fits)
            return purpose == TransactionPurpose.Sale
                ? "Uplata kupoprodajne cijene vezana je za ugovor o kupoprodaji."
                : "Ova vrsta uplate vezana je za ugovor o najmu.";

        var allowed = purpose switch
        {
            TransactionPurpose.Rent => status is ContractStatus.Active or ContractStatus.Completed or ContractStatus.Terminated,
            TransactionPurpose.Deposit or TransactionPurpose.Sale => status is ContractStatus.Draft or ContractStatus.Active,
            _ => status is ContractStatus.Active or ContractStatus.Completed
        };

        return allowed ? null : "Za ugovor u ovom statusu nije moguće evidentirati ovu vrstu uplate.";
    }

    public static List<TransactionPurpose> AllowedPurposes(ContractType type, ContractStatus status)
        => Enum.GetValues<TransactionPurpose>().Where(p => CanRecord(p, type, status) is null).ToList();

    public static List<(string Field, string Message)> ValidateAmount(decimal amount)
    {
        var errors = new List<(string Field, string Message)>();

        if (amount <= 0) errors.Add(("Amount", "Iznos mora biti veći od nule."));
        else if (amount > MaxAmount) errors.Add(("Amount", "Iznos je prevelik."));
        else if (decimal.Round(amount, 2) != amount) errors.Add(("Amount", "Najviše dvije decimale."));

        return errors;
    }

    /// <summary>The payment cannot be in the future or earlier than the request the contract came from.</summary>
    public static List<(string Field, string Message)> ValidatePaymentDate(DateOnly date, DateOnly requestedOn, DateOnly today)
    {
        var errors = new List<(string Field, string Message)>();

        if (date > today.AddDays(FutureToleranceDays))
            errors.Add(("PaymentDate", "Datum uplate ne može biti u budućnosti."));
        else if (date < requestedOn)
            errors.Add(("PaymentDate", "Datum uplate ne može biti prije slanja zahtjeva."));

        return errors;
    }

    /// <summary>"Other" payments need an explanation, and no note may be longer than the limit.</summary>
    public static string? ValidateNote(TransactionPurpose purpose, string? note)
    {
        if (purpose == TransactionPurpose.Other && string.IsNullOrWhiteSpace(note))
            return "Za ovu vrstu uplate unesite napomenu (za šta se plaća).";
        if (note is { Length: > MaxNoteLength })
            return $"Najviše {MaxNoteLength} znakova.";
        return null;
    }
}

public static class TransactionStatusRules
{
    /// <summary>Only a pending transaction can be decided; Completed and Failed are final (corrections go through refunds).</summary>
    public static TransactionStatus? Apply(TransactionStatus current, TransactionAction action) => (current, action) switch
    {
        (TransactionStatus.Pending, TransactionAction.Confirm) => TransactionStatus.Completed,
        (TransactionStatus.Pending, TransactionAction.Fail) => TransactionStatus.Failed,
        _ => null
    };
}

public static class PaymentMath
{
    /// <summary>What is still open on an item: its limit minus everything already recorded (pending and completed).</summary>
    public static decimal Remaining(decimal limit, decimal used) => Math.Max(0m, limit - used);

    /// <summary>An installment is paid when the confirmed payments cover its amount.</summary>
    public static bool IsCovered(decimal installmentAmount, decimal completed) => completed >= installmentAmount;
}