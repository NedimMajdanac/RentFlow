using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Ledger.Common;


/// <summary>The filters of the view, the same for the list and for the totals.</summary>
public record LedgerFilter
{
    /// <summary>Payments only or refunds only; both when left out.</summary>
    public LedgerKind? Kind { get; init; }
    public LedgerStatus? Status { get; init; }

    /// <summary>The purpose of the payment; for a refund, the purpose of the payment it returns.</summary>
    public TransactionPurpose? Purpose { get; init; }

    /// <summary>Incoming or Outgoing; None or left out means both. Ignored in the admin view of all records.</summary>
    public LedgerDirection? Direction { get; init; }

    public ContractType? ContractType { get; init; }
    public int? ContractId { get; init; }

    /// <summary>The currency the money actually moved in (the paid currency of a payment, the currency of a refund).</summary>
    public int? CurrencyId { get; init; }

    /// <summary>One payment together with its refunds.</summary>
    public int? TransactionId { get; init; }

    public DateOnly? From { get; init; }
    public DateOnly? To { get; init; }
}

/// <summary>The original payment of a refund. It always stays in the history unchanged.</summary>
public sealed class LedgerOriginalDto
{
    public required int TransactionId { get; init; }
    public required DateOnly PaymentDate { get; init; }
    public required decimal PaidAmount { get; init; }
    public required string PaidCurrencyCode { get; init; }
    public required LedgerStatus Status { get; init; }
}

/// <summary>What was returned of a payment, in the currency the payment was made in.</summary>
public sealed class LedgerRefundTotalsDto
{
    public required int Count { get; init; }        // refunds that are not rejected
    public required decimal Refunded { get; init; } // completed
    public required decimal Pending { get; init; }  // reserved by refunds that wait for a decision
}

/// <summary>One line of the view: a payment or a refund, with the same fields.</summary>
public sealed class LedgerEntryDto
{
    public required LedgerKind Kind { get; init; }
    public required int Id { get; init; }                  // the id of the payment or of the refund, by Kind
    public required DateOnly Date { get; init; }           // payment date, or refund date
    public required LedgerStatus Status { get; init; }
    public required TransactionPurpose Purpose { get; init; }
    public required LedgerDirection Direction { get; init; }

    public required int ContractId { get; init; }
    public required ContractType ContractType { get; init; }
    public required string DocumentNumber { get; init; }
    public required string PropertyTitle { get; init; }
    public required string PayerName { get; init; }        // pays, and gets the money back
    public required string ReceiverName { get; init; }     // receives, and returns the money

    /// <summary>What actually moved, in the currency it moved in.</summary>
    public required decimal Amount { get; init; }
    public required string CurrencyCode { get; init; }

    /// <summary>
    /// The conversion that produced Amount: the contract amount into the paid currency (payment), or the amount of
    /// the original payment into the refund currency (refund). Rate 1 and Converted false when the currencies are the same.
    /// </summary>
    public required decimal SourceAmount { get; init; }
    public required string SourceCurrencyCode { get; init; }
    public required decimal AppliedRate { get; init; }
    public required bool Converted { get; init; }
    public required DateTime? RateValidFromUtc { get; init; }

    /// <summary>The effect on the obligation (installment, deposit or sale price), in the currency of the contract.</summary>
    public required decimal ContractAmount { get; init; }
    public required string ContractCurrencyCode { get; init; }

    /// <summary>The note of a payment, or the reason of a refund.</summary>
    public required string? Note { get; init; }
    public required string? ResolutionNote { get; init; }
    public required DateTime CreatedAtUtc { get; init; }
    public required DateTime? ExecutedAtUtc { get; init; }

    /// <summary>Only for a refund: the payment it returns.</summary>
    public required LedgerOriginalDto? Original { get; init; }

    /// <summary>Only for a payment: how much of it was returned.</summary>
    public required LedgerRefundTotalsDto? Refunds { get; init; }
}

public sealed class LedgerCurrencyTotalDto
{
    public required string CurrencyCode { get; init; }
    public required decimal Incoming { get; init; }
    public required decimal Outgoing { get; init; }
    public required decimal Net { get; init; }
}

public sealed class LedgerSummaryDto
{
    public required int PaymentCount { get; init; }
    public required int RefundCount { get; init; }
    public required int PendingCount { get; init; }
    public required int CompletedCount { get; init; }
    public required int FailedCount { get; init; }

    /// <summary>Completed entries only, per currency. Currencies are never added together.</summary>
    public required List<LedgerCurrencyTotalDto> Totals { get; init; }
}

/// <summary>One row as read from the database, before it becomes a DTO. Payments and refunds share it.</summary>
public sealed class LedgerRow
{
    public LedgerKind Kind { get; set; }
    public int Id { get; set; }
    public DateOnly Date { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? ExecutedAtUtc { get; set; }

    public TransactionStatus? TxStatus { get; set; }   // set for a payment
    public RefundStatus? RfStatus { get; set; }        // set for a refund
    public TransactionPurpose Purpose { get; set; }

    public int ContractId { get; set; }
    public ContractType ContractType { get; set; }
    public string PropertyTitle { get; set; } = "";
    public int ReceiverId { get; set; }
    public string ReceiverName { get; set; } = "";
    public int PayerId { get; set; }
    public string PayerName { get; set; } = "";

    public decimal Amount { get; set; }
    public string CurrencyCode { get; set; } = "";
    public decimal SourceAmount { get; set; }
    public string SourceCurrencyCode { get; set; } = "";
    public decimal AppliedRate { get; set; }
    public DateTime? RateValidFromUtc { get; set; }
    public decimal ContractAmount { get; set; }
    public string ContractCurrencyCode { get; set; } = "";

    public string? Text { get; set; }
    public string? ResolutionNote { get; set; }

    // refund only
    public int? OriginalTransactionId { get; set; }
    public DateOnly? OriginalPaymentDate { get; set; }
    public decimal? OriginalPaidAmount { get; set; }
    public string? OriginalPaidCurrencyCode { get; set; }
    public TransactionStatus? OriginalStatus { get; set; }

    // payment only
    public decimal Refunded { get; set; }
    public decimal PendingRefund { get; set; }
    public int RefundCount { get; set; }
}