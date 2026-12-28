using RentFlow.Application.Abstractions;
using RentFlow.Application.Modules.Contracts.Documents;
using RentFlow.Domain.Entities;
using RentFlow.Domain.Entities.Finance;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Ledger.Common;

public static class LedgerSources
{
    public static IQueryable<TransactionEntity> LedgerPayments(this IAppDbContext ctx, LedgerFilter f, int userId, bool all)
    {
        var q = ctx.Transactions.AsNoTracking().Where(t => !t.IsDeleted);

        if (!all) q = q.Where(t => t.Contract.SellerOrLandlordId == userId || t.Contract.BuyerOrTenantId == userId);

        if (f.Status is { } s) { var status = LedgerRules.ToTransactionStatus(s); q = q.Where(t => t.Status == status); }
        if (f.Purpose is { } purpose) q = q.Where(t => t.Purpose == purpose);
        if (f.ContractType is { } type) q = q.Where(t => t.Contract.ContractType == type);
        if (f.ContractId is { } contractId) q = q.Where(t => t.ContractId == contractId);
        if (f.CurrencyId is { } currencyId) q = q.Where(t => t.PaidCurrencyId == currencyId);
        if (f.TransactionId is { } transactionId) q = q.Where(t => t.Id == transactionId);
        if (f.From is { } from) q = q.Where(t => t.PaymentDate >= from);
        if (f.To is { } to) q = q.Where(t => t.PaymentDate <= to);

        if (!all && f.Direction == LedgerDirection.Incoming) q = q.Where(t => t.Contract.SellerOrLandlordId == userId);
        if (!all && f.Direction == LedgerDirection.Outgoing) q = q.Where(t => t.Contract.BuyerOrTenantId == userId);

        return q;
    }

    public static IQueryable<TransactionEntity> Ordered(this IQueryable<TransactionEntity> q, bool ascending) => ascending
        ? q.OrderBy(t => t.PaymentDate).ThenBy(t => t.CreatedAtUtc).ThenBy(t => t.Id)
        : q.OrderByDescending(t => t.PaymentDate).ThenByDescending(t => t.CreatedAtUtc).ThenByDescending(t => t.Id);

    public static IQueryable<LedgerRow> ToRows(this IQueryable<TransactionEntity> q) => q.Select(t => new LedgerRow
    {
        Kind = LedgerKind.Payment,
        Id = t.Id,
        Date = t.PaymentDate,
        CreatedAtUtc = t.CreatedAtUtc,
        ExecutedAtUtc = t.ExecutedAtUtc,
        TxStatus = t.Status,
        Purpose = t.Purpose,
        ContractId = t.ContractId,
        ContractType = t.Contract.ContractType,
        PropertyTitle = t.Contract.Request.Listing.Title,
        ReceiverId = t.Contract.SellerOrLandlordId,
        ReceiverName = t.Contract.SellerOrLandlord.Firstname + " " + t.Contract.SellerOrLandlord.Lastname,
        PayerId = t.Contract.BuyerOrTenantId,
        PayerName = t.Payer.Firstname + " " + t.Payer.Lastname,
        Amount = t.PaidAmount,
        CurrencyCode = t.PaidCurrency.Code,                      
        SourceAmount = t.OriginalAmount,
        SourceCurrencyCode = t.OriginalCurrency.Code,
        AppliedRate = t.AppliedRate,
        RateValidFromUtc = t.RateValidFromUtc,
        ContractAmount = t.OriginalAmount,
        ContractCurrencyCode = t.OriginalCurrency.Code,
        Text = t.Note,
        ResolutionNote = t.ResolutionNote,
        Refunded = t.Refunds.Where(r => !r.IsDeleted && r.Status == RefundStatus.Completed).Sum(r => r.TransactionAmount),
        PendingRefund = t.Refunds.Where(r => !r.IsDeleted && r.Status == RefundStatus.Pending).Sum(r => r.TransactionAmount),
        RefundCount = t.Refunds.Count(r => !r.IsDeleted && r.Status != RefundStatus.Failed)
    });

    public static IQueryable<RefundEntity> LedgerRefunds(this IAppDbContext ctx, LedgerFilter f, int userId, bool all)
    {
        var q = ctx.Refunds.AsNoTracking().Where(r => !r.IsDeleted);

        if (!all)
            q = q.Where(r => r.Transaction.Contract.SellerOrLandlordId == userId || r.Transaction.Contract.BuyerOrTenantId == userId);

        if (f.Status is { } s) { var status = LedgerRules.ToRefundStatus(s); q = q.Where(r => r.Status == status); }
        if (f.Purpose is { } purpose) q = q.Where(r => r.Transaction.Purpose == purpose);
        if (f.ContractType is { } type) q = q.Where(r => r.Transaction.Contract.ContractType == type);
        if (f.ContractId is { } contractId) q = q.Where(r => r.Transaction.ContractId == contractId);
        if (f.CurrencyId is { } currencyId) q = q.Where(r => r.CurrencyId == currencyId);
        if (f.TransactionId is { } transactionId) q = q.Where(r => r.TransactionId == transactionId);
        if (f.From is { } from) q = q.Where(r => r.RefundDate >= from);
        if (f.To is { } to) q = q.Where(r => r.RefundDate <= to);

        if (!all && f.Direction == LedgerDirection.Incoming) q = q.Where(r => r.Transaction.Contract.BuyerOrTenantId == userId);
        if (!all && f.Direction == LedgerDirection.Outgoing) q = q.Where(r => r.Transaction.Contract.SellerOrLandlordId == userId);

        return q;
    }

    public static IQueryable<RefundEntity> Ordered(this IQueryable<RefundEntity> q, bool ascending) => ascending
        ? q.OrderBy(r => r.RefundDate).ThenBy(r => r.CreatedAtUtc).ThenBy(r => r.Id)
        : q.OrderByDescending(r => r.RefundDate).ThenByDescending(r => r.CreatedAtUtc).ThenByDescending(r => r.Id);

    public static IQueryable<LedgerRow> ToRows(this IQueryable<RefundEntity> q) => q.Select(r => new LedgerRow
    {
        Kind = LedgerKind.Refund,
        Id = r.Id,
        Date = r.RefundDate,
        CreatedAtUtc = r.CreatedAtUtc,
        ExecutedAtUtc = r.ExecutedAtUtc,
        RfStatus = r.Status,
        Purpose = r.Transaction.Purpose,
        ContractId = r.Transaction.ContractId,
        ContractType = r.Transaction.Contract.ContractType,
        PropertyTitle = r.Transaction.Contract.Request.Listing.Title,
        ReceiverId = r.Transaction.Contract.SellerOrLandlordId,
        ReceiverName = r.Transaction.Contract.SellerOrLandlord.Firstname + " " + r.Transaction.Contract.SellerOrLandlord.Lastname,
        PayerId = r.Transaction.Contract.BuyerOrTenantId,
        PayerName = r.Transaction.Payer.Firstname + " " + r.Transaction.Payer.Lastname,
        Amount = r.Amount,
        CurrencyCode = r.Currency.Code,                          
        SourceAmount = r.TransactionAmount,
        SourceCurrencyCode = r.Transaction.PaidCurrency.Code,
        AppliedRate = r.AppliedRate,
        RateValidFromUtc = r.RateValidFromUtc,
        ContractAmount = r.ContractAmount,
        ContractCurrencyCode = r.Transaction.OriginalCurrency.Code,
        Text = r.Reason,
        ResolutionNote = r.ResolutionNote,
        OriginalTransactionId = r.TransactionId,
        OriginalPaymentDate = r.Transaction.PaymentDate,
        OriginalPaidAmount = r.Transaction.PaidAmount,
        OriginalPaidCurrencyCode = r.Transaction.PaidCurrency.Code,
        OriginalStatus = r.Transaction.Status
    });
}

public static class LedgerMapper
{
    public static LedgerStatus StatusOf(LedgerRow r) => r.Kind == LedgerKind.Payment
        ? LedgerRules.ToLedgerStatus(r.TxStatus!.Value)
        : LedgerRules.ToLedgerStatus(r.RfStatus!.Value);

    /// <summary>The same fields for a payment and for a refund; only the original payment and the refund totals depend on the kind.</summary>
    public static LedgerEntryDto ToDto(LedgerRow r, int userId, bool allRecords) => new()
    {
        Kind = r.Kind,
        Id = r.Id,
        Date = r.Date,
        Status = StatusOf(r),
        Purpose = r.Purpose,
        Direction = allRecords
            ? LedgerDirection.None
            : LedgerRules.DirectionOf(r.Kind, isReceiver: r.ReceiverId == userId, isPayer: r.PayerId == userId),
        ContractId = r.ContractId,
        ContractType = r.ContractType,
        DocumentNumber = ContractDocumentNumber.For(r.ContractType, r.ContractId),
        PropertyTitle = r.PropertyTitle,
        PayerName = r.PayerName,
        ReceiverName = r.ReceiverName,
        Amount = r.Amount,
        CurrencyCode = r.CurrencyCode,
        SourceAmount = r.SourceAmount,
        SourceCurrencyCode = r.SourceCurrencyCode,
        AppliedRate = r.AppliedRate,
        Converted = !string.Equals(r.SourceCurrencyCode, r.CurrencyCode, StringComparison.Ordinal),
        RateValidFromUtc = r.RateValidFromUtc,
        ContractAmount = r.ContractAmount,
        ContractCurrencyCode = r.ContractCurrencyCode,
        Note = r.Text,
        ResolutionNote = r.ResolutionNote,
        CreatedAtUtc = r.CreatedAtUtc,
        ExecutedAtUtc = r.ExecutedAtUtc,
        Original = r.Kind == LedgerKind.Refund
            ? new LedgerOriginalDto
            {
                TransactionId = r.OriginalTransactionId!.Value,
                PaymentDate = r.OriginalPaymentDate!.Value,
                PaidAmount = r.OriginalPaidAmount!.Value,
                PaidCurrencyCode = r.OriginalPaidCurrencyCode!,
                Status = LedgerRules.ToLedgerStatus(r.OriginalStatus!.Value)
            }
            : null,
        Refunds = r.Kind == LedgerKind.Payment
            ? new LedgerRefundTotalsDto { Count = r.RefundCount, Refunded = r.Refunded, Pending = r.PendingRefund }
            : null
    };
}