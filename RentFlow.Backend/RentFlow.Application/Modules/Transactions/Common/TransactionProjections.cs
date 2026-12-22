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
        RefundableAmount = t.Status == TransactionStatus.Completed
            ? t.PaidAmount - t.Refunds.Where(r => !r.IsDeleted && r.Status != RefundStatus.Failed).Sum(r => r.TransactionAmount)
            : 0m,
        CanRefund = t.Status == TransactionStatus.Completed
            && t.Contract.BuyerOrTenantId != userId
            && (t.Contract.SellerOrLandlordId == userId || isAdmin)
            && !(t.Contract.ContractType == ContractType.Sale && t.Contract.Status == ContractStatus.Completed)
            && t.PaidAmount - t.Refunds.Where(r => !r.IsDeleted && r.Status != RefundStatus.Failed).Sum(r => r.TransactionAmount) > 0,
        Refunds = t.Refunds
            .Where(r => !r.IsDeleted)
            .OrderBy(r => r.CreatedAtUtc)
            .Select(r => new TransactionRefundDto
            {
                Id = r.Id,
                Status = r.Status,
                RefundDate = r.RefundDate,
                Amount = r.Amount,
                CurrencyCode = r.Currency.Code,
                TransactionAmount = r.TransactionAmount,
                ContractAmount = r.ContractAmount,
                Reason = r.Reason,
                ResolutionNote = r.ResolutionNote,
                CreatedAtUtc = r.CreatedAtUtc,
                CanResolve = r.Status == RefundStatus.Pending
                 && t.Contract.BuyerOrTenantId != userId
                 && (t.Contract.SellerOrLandlordId == userId || isAdmin)
            })
        .ToList(),
        PaidCurrencyId = t.PaidCurrencyId,
        CanChangeCurrency = t.Status == TransactionStatus.Pending
                    && (t.Contract.SellerOrLandlordId == userId || t.Contract.BuyerOrTenantId == userId || isAdmin),
        CurrencyChanges = t.CurrencyChanges
            .Where(c => !c.IsDeleted)
            .OrderBy(c => c.CreatedAtUtc).ThenBy(c => c.Id)
            .Select(c => new CurrencyChangeDto
            {
                Id = c.Id,
                ChangedAtUtc = c.CreatedAtUtc,
                ChangedByName = c.ChangedBy.Firstname + " " + c.ChangedBy.Lastname,
                PreviousCurrencyCode = c.PreviousPaidCurrency.Code,   // TODO(starter): property name on CurrencyEntity
                PreviousPaidAmount = c.PreviousPaidAmount,
                PreviousAppliedRate = c.PreviousAppliedRate,
                NewCurrencyCode = c.NewPaidCurrency.Code,
                NewPaidAmount = c.NewPaidAmount,
                NewAppliedRate = c.NewAppliedRate,
                Note = c.Note
            })
            .ToList(),
    };
}