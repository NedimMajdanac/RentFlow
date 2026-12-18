using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RentFlow.Domain.Entities;
using RentFlow.Domain.Entities.Finance;

namespace RentFlow.Infrastructure.Configurations;

public class RefundConfiguration : IEntityTypeConfiguration<RefundEntity>
{
    public void Configure(EntityTypeBuilder<RefundEntity> b)
    {
        b.ToTable("Refunds");

        b.Property(x => x.Amount).HasPrecision(18, 2);
        b.Property(x => x.TransactionAmount).HasPrecision(18, 2);
        b.Property(x => x.ContractAmount).HasPrecision(18, 2);
        b.Property(x => x.AppliedRate).HasPrecision(18, 6);
        b.Property(x => x.SourceRateToBase).HasPrecision(28, 12);
        b.Property(x => x.RefundRateToBase).HasPrecision(28, 12);

        b.Property(x => x.Status).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Reason).HasMaxLength(500);
        b.Property(x => x.ResolutionNote).HasMaxLength(500);
        b.Property(x => x.BaseCurrencyCode).HasMaxLength(3);
        b.Property(x => x.IdempotencyKey).HasMaxLength(64);

        b.HasOne(x => x.Transaction).WithMany(t => t.Refunds)
            .HasForeignKey(x => x.TransactionId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.Currency).WithMany()
            .HasForeignKey(x => x.CurrencyId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ExchangeRate).WithMany()
            .HasForeignKey(x => x.ExchangeRateId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.CreatedBy).WithMany()
            .HasForeignKey(x => x.CreatedById).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.ResolvedBy).WithMany()
            .HasForeignKey(x => x.ResolvedById).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => x.TransactionId);
        b.HasIndex(x => x.RefundDate);

        b.HasIndex(x => new { x.CreatedById, x.IdempotencyKey })
            .IsUnique()
            .HasFilter("[IdempotencyKey] IS NOT NULL AND [IsDeleted] = 0");

        string[] frozen =
        [
            nameof(RefundEntity.TransactionId), nameof(RefundEntity.Amount), nameof(RefundEntity.CurrencyId),
            nameof(RefundEntity.ExchangeRateId), nameof(RefundEntity.AppliedRate), nameof(RefundEntity.RefundDate),
            nameof(RefundEntity.TransactionAmount), nameof(RefundEntity.ContractAmount), nameof(RefundEntity.Reason),
            nameof(RefundEntity.CreatedById), nameof(RefundEntity.IdempotencyKey), nameof(RefundEntity.BaseCurrencyCode),
            nameof(RefundEntity.SourceRateToBase), nameof(RefundEntity.RefundRateToBase),
            nameof(RefundEntity.RateValidFromUtc), nameof(RefundEntity.RoundingRuleVersion)
        ];
        foreach (var name in frozen) b.Property(name).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
    }
}