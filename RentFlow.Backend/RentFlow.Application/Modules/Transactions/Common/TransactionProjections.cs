using RentFlow.Domain.Entities;
using RentFlow.Domain.Entities.Finance;
using RentFlow.Domain.Enums;
using System.Linq.Expressions;

namespace RentFlow.Application.Modules.Transactions.Common;

public static class TransactionProjections
{
    /// <summary>One projection used by every query that returns transactions, so they all show the same data.</summary>
    public static Expression<Func<TransactionEntity, TransactionItemDto>> Item(int userId, bool isAdmin) => t => new TransactionItemDto
    {
        Id = t.Id,
        ContractId = t.ContractId,
        ContractType = t.Contract.ContractType,
        PropertyTitle = t.Contract.Request.Listing.Title,
        PayerName = t.Payer.Firstname + " " + t.Payer.Lastname,
        ReceiverName = t.Contract.SellerOrLandlord.Firstname + " " + t.Contract.SellerOrLandlord.Lastname,
        Purpose = t.Purpose,
        Method = t.Method,
        Status = t.Status,
        PaymentDate = t.PaymentDate,
        OriginalAmount = t.OriginalAmount,
        OriginalCurrencyCode = t.OriginalCurrency.Code,  
        PaidAmount = t.PaidAmount,
        PaidCurrencyCode = t.PaidCurrency.Code,
        AppliedRate = t.AppliedRate,
        InstallmentId = t.InstallmentId,
        InstallmentDueDate = t.Installment != null ? (DateOnly?)t.Installment.DueDate : null,
        Note = t.Note,
        ResolutionNote = t.ResolutionNote,
        RecordedByName = t.RecordedBy.Firstname + " " + t.RecordedBy.Lastname,
        ResolvedByName = t.ResolvedBy != null ? t.ResolvedBy.Firstname + " " + t.ResolvedBy.Lastname : null,
        CreatedAtUtc = t.CreatedAtUtc,
        ExecutedAtUtc = t.ExecutedAtUtc,
        CanResolve = t.Status == TransactionStatus.Pending
                     && t.Contract.BuyerOrTenantId != userId
                     && (t.Contract.SellerOrLandlordId == userId || isAdmin),
        Refunds = t.Refunds
            .Where(r => !r.IsDeleted)
            .OrderBy(r => r.CreatedAtUtc)
            .Select(r => new TransactionRefundDto
            {
                Id = r.Id,
                Amount = r.Amount,
                CurrencyCode = r.Currency.Code,
                Reason = r.Reason,
                CreatedAtUtc = r.CreatedAtUtc
            })
            .ToList()
    };
}