using RentFlow.Application.Modules.Contracts.Documents;
using RentFlow.Domain.Entities;
using RentFlow.Domain.Entities.Finance;
using RentFlow.Domain.Enums;
using System.Linq.Expressions;

namespace RentFlow.Application.Modules.Refunds.Common;

/// <summary>The stored snapshot of the conversion from the payment currency to the refund currency.</summary>
public sealed class RefundConversionDto
{
    public required string BaseCurrencyCode { get; init; }
    public required decimal SourceRateToBase { get; init; }
    public required decimal RefundRateToBase { get; init; }
    public required DateTime? RateValidFromUtc { get; init; }
    public required int? ExchangeRateId { get; init; }
    public required int RuleVersion { get; init; }
}

public sealed class RefundItemDto
{
    public required int Id { get; init; }
    public required int TransactionId { get; init; }     // the original payment; it stays in the history
    public required int ContractId { get; init; }
    public required ContractType ContractType { get; init; }
    public required string PropertyTitle { get; init; }
    public required string PayerName { get; init; }      // gets the money back
    public required string ReceiverName { get; init; }   // returns the money
    public required TransactionPurpose Purpose { get; init; }

    public required RefundStatus Status { get; init; }
    public required DateOnly RefundDate { get; init; }

    public required decimal Amount { get; init; }                 // what is returned
    public required string CurrencyCode { get; init; }
    public required decimal TransactionAmount { get; init; }      // the same, in the currency of the payment
    public required string PaymentCurrencyCode { get; init; }
    public required decimal PaymentAmount { get; init; }          // what the original payment was
    public required decimal ContractAmount { get; init; }         // effect on the obligation
    public required string ContractCurrencyCode { get; init; }
    public required decimal AppliedRate { get; init; }
    public required RefundConversionDto Conversion { get; init; }

    public required string? Reason { get; init; }
    public required string? ResolutionNote { get; init; }
    public required string CreatedByName { get; init; }
    public required string? ResolvedByName { get; init; }
    public required DateTime CreatedAtUtc { get; init; }
    public required DateTime? ExecutedAtUtc { get; init; }

    /// <summary>The current user can confirm or reject this refund (pending, and they are the returning side).</summary>
    public required bool CanResolve { get; init; }

    public string DocumentNumber => ContractDocumentNumber.For(ContractType, ContractId);
}

public static class RefundProjections
{
    /// <summary>One projection for every query that returns refunds, so they all show the same data.</summary>
    public static Expression<Func<RefundEntity, RefundItemDto>> Item(int userId, bool isAdmin) => r => new RefundItemDto
    {
        Id = r.Id,
        TransactionId = r.TransactionId,
        ContractId = r.Transaction.ContractId,
        ContractType = r.Transaction.Contract.ContractType,
        PropertyTitle = r.Transaction.Contract.Request.Listing.Title,
        PayerName = r.Transaction.Payer.Firstname + " " + r.Transaction.Payer.Lastname,
        ReceiverName = r.Transaction.Contract.SellerOrLandlord.Firstname + " " + r.Transaction.Contract.SellerOrLandlord.Lastname,
        Purpose = r.Transaction.Purpose,
        Status = r.Status,
        RefundDate = r.RefundDate,
        Amount = r.Amount,
        CurrencyCode = r.Currency.Code,                                   
        TransactionAmount = r.TransactionAmount,
        PaymentCurrencyCode = r.Transaction.PaidCurrency.Code,
        PaymentAmount = r.Transaction.PaidAmount,
        ContractAmount = r.ContractAmount,
        ContractCurrencyCode = r.Transaction.OriginalCurrency.Code,
        AppliedRate = r.AppliedRate,
        Conversion = new RefundConversionDto
        {
            BaseCurrencyCode = r.BaseCurrencyCode,
            SourceRateToBase = r.SourceRateToBase,
            RefundRateToBase = r.RefundRateToBase,
            RateValidFromUtc = r.RateValidFromUtc,
            ExchangeRateId = r.ExchangeRateId,
            RuleVersion = r.RoundingRuleVersion
        },
        Reason = r.Reason,
        ResolutionNote = r.ResolutionNote,
        CreatedByName = r.CreatedBy.Firstname + " " + r.CreatedBy.Lastname,
        ResolvedByName = r.ResolvedBy != null ? r.ResolvedBy.Firstname + " " + r.ResolvedBy.Lastname : null,
        CreatedAtUtc = r.CreatedAtUtc,
        ExecutedAtUtc = r.ExecutedAtUtc,
        CanResolve = r.Status == RefundStatus.Pending
                     && r.Transaction.Contract.BuyerOrTenantId != userId
                     && (r.Transaction.Contract.SellerOrLandlordId == userId || isAdmin)
    };
}