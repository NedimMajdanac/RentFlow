using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Domain.Entities;
using RentFlow.Domain.Entities.Finance;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Transactions.Common;

public static class InstallmentBalances
{
    /// <summary>Keeps the old call: a payment is being confirmed right now.</summary>
    public static Task MarkPaidIfCoveredAsync(
        this IAppDbContext ctx, RentInstallmentEntity installment, decimal justCompleted, CancellationToken ct)
        => ctx.SyncInstallmentStatusAsync(installment, justCompleted, 0m, ct);

    /// <summary>
    /// Sets the status of an installment from what is already saved plus the change that is happening right now
    /// (a payment being confirmed, a refund being completed). Net paid = confirmed payments minus completed refunds.
    /// Paid when the net amount covers the installment, otherwise unpaid; a cancelled installment never changes.
    /// </summary>
    public static async Task SyncInstallmentStatusAsync(
        this IAppDbContext ctx, RentInstallmentEntity installment,
        decimal extraCompleted, decimal extraRefunded, CancellationToken ct)
    {
        if (installment.Status == InstallmentStatus.Cancelled) return;

        var completed = await ctx.Transactions
            .Where(t => !t.IsDeleted && t.InstallmentId == installment.Id && t.Status == TransactionStatus.Completed)
            .SumAsync(t => t.OriginalAmount, ct);

        var refunded = await ctx.Refunds
            .Where(r => !r.IsDeleted && r.Status == RefundStatus.Completed && r.Transaction.InstallmentId == installment.Id)
            .SumAsync(r => r.ContractAmount, ct);

        var net = completed + extraCompleted - refunded - extraRefunded;
        installment.Status = PaymentMath.IsCovered(installment.Amount, net) ? InstallmentStatus.Paid : InstallmentStatus.Unpaid;
    }
}