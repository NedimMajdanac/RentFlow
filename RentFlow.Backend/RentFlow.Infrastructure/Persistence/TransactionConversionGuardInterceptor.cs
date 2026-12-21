using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using RentFlow.Domain.Entities;
using RentFlow.Domain.Entities.Finance;
using RentFlow.Domain.Enums;

namespace RentFlow.Infrastructure.Persistence;

/// <summary>
/// The conversion of a payment (the paid currency, the paid amount and the rates) may change only while the payment
/// is still pending. Once it is completed or rejected it is history: this refuses any change, whatever code tries it.
/// </summary>
public sealed class TransactionConversionGuardInterceptor : SaveChangesInterceptor
{
    private static readonly string[] ConversionFields =
    [
        nameof(TransactionEntity.PaidCurrencyId), nameof(TransactionEntity.PaidAmount),
        nameof(TransactionEntity.AppliedRate), nameof(TransactionEntity.ExchangeRateId),
        nameof(TransactionEntity.BaseCurrencyCode), nameof(TransactionEntity.OriginalRateToBase),
        nameof(TransactionEntity.PaidRateToBase), nameof(TransactionEntity.RateValidFromUtc),
        nameof(TransactionEntity.RoundingRuleVersion)
    ];

    public override InterceptionResult<int> SavingChanges(DbContextEventData eventData, InterceptionResult<int> result)
    {
        Check(eventData.Context);
        return result;
    }

    public override ValueTask<InterceptionResult<int>> SavingChangesAsync(
        DbContextEventData eventData, InterceptionResult<int> result, CancellationToken cancellationToken = default)
    {
        Check(eventData.Context);
        return new ValueTask<InterceptionResult<int>>(result);
    }

    private static void Check(DbContext? context)
    {
        if (context is null) return;

        foreach (var entry in context.ChangeTracker.Entries<TransactionEntity>().Where(e => e.State == EntityState.Modified))
        {
            // the status the row had when it was loaded: a payment that is being confirmed in this very save was pending
            var wasPending = entry.OriginalValues.GetValue<TransactionStatus>(nameof(TransactionEntity.Status)) == TransactionStatus.Pending;
            if (wasPending) continue;

            var changed = ConversionFields.FirstOrDefault(f => entry.Property(f).IsModified);
            if (changed is not null)
                throw new InvalidOperationException(
                    $"The conversion of a payment that is no longer pending cannot be changed ({changed}).");
        }
    }
}