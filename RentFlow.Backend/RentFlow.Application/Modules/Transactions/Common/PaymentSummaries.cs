using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Transactions.Common;

public sealed record InstallmentFacts(int Id, DateOnly DueDate, decimal Amount, InstallmentStatus Status);

/// <param name="Refunded">Completed refunds of this payment, in the contract currency (they reopen the obligation).</param>
public sealed record PaymentFacts(
    TransactionPurpose Purpose, TransactionStatus Status, decimal Amount, int? InstallmentId, decimal Refunded = 0m);

public static class PaymentSummaries
{
    public static List<InstallmentDto> Installments(
        IReadOnlyList<InstallmentFacts> installments, IReadOnlyList<PaymentFacts> payments, DateOnly today)
    {
        decimal Sum(int id, TransactionStatus status) => payments
            .Where(p => p.InstallmentId == id && p.Purpose == TransactionPurpose.Rent && p.Status == status)
            .Sum(p => status == TransactionStatus.Completed ? p.Amount - p.Refunded : p.Amount);

        return installments.OrderBy(i => i.DueDate).Select(i =>
        {
            var paid = Sum(i.Id, TransactionStatus.Completed);
            var pending = Sum(i.Id, TransactionStatus.Pending);

            return new InstallmentDto
            {
                Id = i.Id,
                DueDate = i.DueDate,
                Amount = i.Amount,
                Status = i.Status,
                Paid = paid,
                Pending = pending,
                Remaining = i.Status == InstallmentStatus.Unpaid ? PaymentMath.Remaining(i.Amount, paid + pending) : 0m,
                IsOverdue = i.Status == InstallmentStatus.Unpaid && i.DueDate < today
            };
        }).ToList();
    }

    public static PaymentSummaryDto Summary(
        ContractType type, decimal contractAmount, decimal? deposit,
        IReadOnlyList<InstallmentDto> installments, IReadOnlyList<PaymentFacts> payments)
    {
        var agreed = type == ContractType.Rent
            ? installments.Where(i => i.Status != InstallmentStatus.Cancelled).Sum(i => i.Amount) + (deposit ?? 0m)
            : contractAmount;

        decimal Of(TransactionStatus status) => payments
            .Where(p => p.Status == status && p.Purpose != TransactionPurpose.Other)
            .Sum(p => status == TransactionStatus.Completed ? p.Amount - p.Refunded : p.Amount);

        var paid = Of(TransactionStatus.Completed);
        var pending = Of(TransactionStatus.Pending);

        var overdue = installments.Where(i => i.IsOverdue).ToList();

        return new PaymentSummaryDto
        {
            Agreed = agreed,
            Paid = paid,
            Pending = pending,
            Remaining = PaymentMath.Remaining(agreed, paid + pending),
            OverdueAmount = overdue.Sum(i => PaymentMath.Remaining(i.Amount, i.Paid)),
            OverdueCount = overdue.Count,
            OtherPaid = payments
                .Where(p => p.Purpose == TransactionPurpose.Other && p.Status == TransactionStatus.Completed)
                .Sum(p => p.Amount - p.Refunded)
        };
    }
}