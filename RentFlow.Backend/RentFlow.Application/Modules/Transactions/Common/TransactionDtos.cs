using RentFlow.Application.Modules.Contracts.Documents;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Transactions.Common;

public sealed class TransactionRefundDto
{
    public required int Id { get; init; }
    public required decimal Amount { get; init; }
    public required string CurrencyCode { get; init; }
    public required string? Reason { get; init; }
    public required DateTime CreatedAtUtc { get; init; }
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