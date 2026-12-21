using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RentFlow.Domain.Entities;
using RentFlow.Domain.Entities.Finance;

namespace RentFlow.Infrastructure.Database.Configurations.Finance;

public class TransactionCurrencyChangeConfiguration : IEntityTypeConfiguration<TransactionCurrencyChangeEntity>
{
    public void Configure(EntityTypeBuilder<TransactionCurrencyChangeEntity> b)
    {
        b.ToTable("TransactionCurrencyChanges");

        b.Property(x => x.PreviousPaidAmount).HasPrecision(18, 2);
        b.Property(x => x.NewPaidAmount).HasPrecision(18, 2);
        b.Property(x => x.PreviousAppliedRate).HasPrecision(18, 6);
        b.Property(x => x.NewAppliedRate).HasPrecision(18, 6);
        b.Property(x => x.PreviousPaidRateToBase).HasPrecision(28, 12);
        b.Property(x => x.NewPaidRateToBase).HasPrecision(28, 12);
        b.Property(x => x.Note).HasMaxLength(500);

        b.HasOne(x => x.Transaction).WithMany(t => t.CurrencyChanges)
            .HasForeignKey(x => x.TransactionId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ChangedBy).WithMany()
            .HasForeignKey(x => x.ChangedById).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.PreviousPaidCurrency).WithMany()
            .HasForeignKey(x => x.PreviousPaidCurrencyId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.NewPaidCurrency).WithMany()
            .HasForeignKey(x => x.NewPaidCurrencyId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => x.TransactionId);

        // the history is never edited: EF refuses to save a changed value
        string[] frozen =
        [
            nameof(TransactionCurrencyChangeEntity.TransactionId), nameof(TransactionCurrencyChangeEntity.ChangedById),
            nameof(TransactionCurrencyChangeEntity.PreviousPaidCurrencyId), nameof(TransactionCurrencyChangeEntity.PreviousPaidAmount),
            nameof(TransactionCurrencyChangeEntity.PreviousAppliedRate), nameof(TransactionCurrencyChangeEntity.PreviousPaidRateToBase),
            nameof(TransactionCurrencyChangeEntity.NewPaidCurrencyId), nameof(TransactionCurrencyChangeEntity.NewPaidAmount),
            nameof(TransactionCurrencyChangeEntity.NewAppliedRate), nameof(TransactionCurrencyChangeEntity.NewPaidRateToBase),
            nameof(TransactionCurrencyChangeEntity.Note)
        ];
        foreach (var name in frozen) b.Property(name).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
    }
}