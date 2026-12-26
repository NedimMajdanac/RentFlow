using RentFlow.Application.Modules.Contracts.Documents;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Transactions.Common;

public sealed class TransactionRefundDto
{
    public required int Id { get; init; }
    public required RefundStatus Status { get; init; }
    public required DateOnly RefundDate { get; init; }
    public required decimal Amount { get; init; }              // what was returned, in the refund currency
    public required string CurrencyCode { get; init; }
    public required decimal TransactionAmount { get; init; }   // the same, in the currency of the payment
    public required decimal ContractAmount { get; init; }      // the effect on the obligation, in the contract currency
    public required string? Reason { get; init; }
    public required string? ResolutionNote { get; init; }
    public required DateTime CreatedAtUtc { get; init; }
    public required bool CanResolve { get; init; }
}

public sealed class TransactionItemDto
{
    public required int Id { get; init; }
    public required int ContractId { get; init; }
    public required ContractType ContractType { get; init; }
    public required string PropertyTitle { get; init; }
    public required string PayerName { get; init; }
    public required string ReceiverName { get; init; }

    public required TransactionPurpose Purpose { get; init; }
    public required PaymentMethod Method { get; init; }
    public required TransactionStatus Status { get; init; }
    public required DateOnly PaymentDate { get; init; }

    public required decimal OriginalAmount { get; init; }
    public required string OriginalCurrencyCode { get; init; }
    public required decimal PaidAmount { get; init; }
    public required string PaidCurrencyCode { get; init; }
    public required decimal AppliedRate { get; init; }

    public required int? InstallmentId { get; init; }
    public required DateOnly? InstallmentDueDate { get; init; }

    public required string? Note { get; init; }
    public required string? ResolutionNote { get; init; }
    public required string RecordedByName { get; init; }
    public required string? ResolvedByName { get; init; }
    public required DateTime CreatedAtUtc { get; init; }
    public required DateTime? ExecutedAtUtc { get; init; }

    /// <summary>The current user can confirm or reject this (pending, and they are the receiving side).</summary>
    public required bool CanResolve { get; init; }

    public required List<TransactionRefundDto> Refunds { get; init; }

    public string DocumentNumber => ContractDocumentNumber.For(ContractType, ContractId);

    /// <summary>What can still be refunded, in the currency of the payment (rejected refunds do not count; pending ones are reserved).</summary>
    public required decimal RefundableAmount { get; init; }

    /// <summary>The current user can record a refund for this payment.</summary>
    public required bool CanRefund { get; init; }

    /// <summary>Id of the currency the payment is paid in (the confirmation sends it back as "what I reviewed").</summary>
    public required int PaidCurrencyId { get; init; }

    /// <summary>The currency can still be changed: the payment is pending and the current user is a party of the contract (or an admin).</summary>
    public required bool CanChangeCurrency { get; init; }

    /// <summary>Every change of the currency, oldest first. Empty when the currency was never changed.</summary>
    public required List<CurrencyChangeDto> CurrencyChanges { get; init; }
}

public sealed class InstallmentDto
{
    public required int Id { get; init; }
    public required DateOnly DueDate { get; init; }
    public required decimal Amount { get; init; }
    public required InstallmentStatus Status { get; init; }
    public required decimal Paid { get; init; }        
    public required decimal Pending { get; init; }     
    public required decimal Remaining { get; init; }   
    public required bool IsOverdue { get; init; }
}

public sealed class PaymentSummaryDto
{
    public required decimal Agreed { get; init; }       
    public required decimal Paid { get; init; }         
    public required decimal Pending { get; init; }
    public required decimal Remaining { get; init; }
    public required decimal OverdueAmount { get; init; }
    public required int OverdueCount { get; init; }
    public required decimal OtherPaid { get; init; }    
}

public sealed class CurrencyTotalDto
{
    public required string CurrencyCode { get; init; }
    public required decimal Amount { get; init; }
}

public sealed class CurrencyChangeDto
{
    public required int Id { get; init; }
    public required DateTime ChangedAtUtc { get; init; }
    public required string ChangedByName { get; init; }
    public required string PreviousCurrencyCode { get; init; }
    public required decimal PreviousPaidAmount { get; init; }
    public required decimal PreviousAppliedRate { get; init; }
    public required string NewCurrencyCode { get; init; }
    public required decimal NewPaidAmount { get; init; }
    public required decimal NewAppliedRate { get; init; }
    public required string? Note { get; init; }
}