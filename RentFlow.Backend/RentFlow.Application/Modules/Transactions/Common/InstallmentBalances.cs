using Microsoft.EntityFrameworkCore;
using RentFlow.Application.Abstractions;
using RentFlow.Domain.Entities;
using RentFlow.Domain.Entities.Finance;
using RentFlow.Domain.Enums;

namespace RentFlow.Application.Modules.Transactions.Common;

public static class InstallmentBalances
{
    /// <summary>
    /// Marks the installment as paid when the confirmed payments (already saved ones plus the one that is being
    /// confirmed right now) cover its amount.
    /// </summary>
    public static async Task MarkPaidIfCoveredAsync(
        this IAppDbContext ctx, RentInstallmentEntity installment, decimal justCompleted, CancellationToken ct)
    {
        var completed = await ctx.Transactions
            .Where(t => !t.IsDeleted && t.InstallmentId == installment.Id && t.Status == TransactionStatus.Completed)
            .SumAsync(t => t.OriginalAmount, ct);

        if (PaymentMath.IsCovered(installment.Amount, completed + justCompleted))
            installment.Status = InstallmentStatus.Paid;
    }
}