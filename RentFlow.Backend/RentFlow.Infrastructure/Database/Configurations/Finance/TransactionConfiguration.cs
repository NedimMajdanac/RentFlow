using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RentFlow.Domain.Entities;
using RentFlow.Domain.Entities.Finance;

namespace RentFlow.Infrastructure.Configurations;

public class TransactionConfiguration : IEntityTypeConfiguration<TransactionEntity>
{
    public void Configure(EntityTypeBuilder<TransactionEntity> b)
    {
        b.ToTable("Transactions");

        b.Property(x => x.OriginalAmount).HasPrecision(18, 2);
        b.Property(x => x.PaidAmount).HasPrecision(18, 2);
        b.Property(x => x.AppliedRate).HasPrecision(18, 6);

        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Purpose).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Method).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Note).HasMaxLength(500);
        b.Property(x => x.ResolutionNote).HasMaxLength(500);
        b.Property(x => x.IdempotencyKey).HasMaxLength(64);

        b.HasOne(x => x.Contract).WithMany(c => c.Transactions)
            .HasForeignKey(x => x.ContractId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Installment).WithMany()
            .HasForeignKey(x => x.InstallmentId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Payer).WithMany()
            .HasForeignKey(x => x.PayerId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.RecordedBy).WithMany()
            .HasForeignKey(x => x.RecordedById).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ResolvedBy).WithMany()
            .HasForeignKey(x => x.ResolvedById).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.OriginalCurrency).WithMany()
            .HasForeignKey(x => x.OriginalCurrencyId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.PaidCurrency).WithMany()
            .HasForeignKey(x => x.PaidCurrencyId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ExchangeRate).WithMany()
            .HasForeignKey(x => x.ExchangeRateId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => new { x.ContractId, x.PaymentDate });
        b.HasIndex(x => x.InstallmentId);

        // a retry with the same key must not create a second transaction (keys are per person)
        b.HasIndex(x => new { x.RecordedById, x.IdempotencyKey })
            .IsUnique()
            .HasFilter("[IdempotencyKey] IS NOT NULL AND [IsDeleted] = 0");

        b.Property(x => x.BaseCurrencyCode).HasMaxLength(3);
        b.Property(x => x.OriginalRateToBase).HasPrecision(28, 12);
        b.Property(x => x.PaidRateToBase).HasPrecision(28, 12);

        // The recorded money and its conversion are history: EF refuses to save a changed value.
        // Corrections go through a rejection (the status) or a refund, never through an edit.
        string[] frozen =
        [
            nameof(TransactionEntity.ContractId), nameof(TransactionEntity.InstallmentId), nameof(TransactionEntity.PayerId),
            nameof(TransactionEntity.RecordedById), nameof(TransactionEntity.Purpose), nameof(TransactionEntity.Method),
            nameof(TransactionEntity.PaymentDate), nameof(TransactionEntity.IdempotencyKey),
            nameof(TransactionEntity.OriginalAmount), nameof(TransactionEntity.OriginalCurrencyId),
            nameof(TransactionEntity.PaidAmount), nameof(TransactionEntity.PaidCurrencyId),
            nameof(TransactionEntity.AppliedRate), nameof(TransactionEntity.ExchangeRateId),
            nameof(TransactionEntity.BaseCurrencyCode), nameof(TransactionEntity.OriginalRateToBase),
            nameof(TransactionEntity.PaidRateToBase), nameof(TransactionEntity.RateValidFromUtc),
            nameof(TransactionEntity.RoundingRuleVersion)
        ];
        foreach (var name in frozen) b.Property(name).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
    }
}