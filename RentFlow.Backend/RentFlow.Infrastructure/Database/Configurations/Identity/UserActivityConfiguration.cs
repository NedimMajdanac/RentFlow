using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RentFlow.Domain.Entities;
using RentFlow.Domain.Entities.Identity;

namespace RentFlow.Infrastructure.Database.Configurations.Identity;

public class UserActivityConfiguration : IEntityTypeConfiguration<UserActivityEntity>
{
    public void Configure(EntityTypeBuilder<UserActivityEntity> b)
    {
        b.ToTable("UserActivities");

        b.Property(x => x.Type).HasConversion<string>().HasMaxLength(40);
        b.Property(x => x.EntityType).HasConversion<string>().HasMaxLength(20);
        b.Property(x => x.Description).HasMaxLength(500);

        b.HasOne(x => x.User).WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => x.OccurredAtUtc);
        b.HasIndex(x => new { x.UserId, x.OccurredAtUtc });
        b.HasIndex(x => new { x.Type, x.OccurredAtUtc });
        b.HasIndex(x => new { x.EntityType, x.EntityId });

        string[] frozen =
        [
            nameof(UserActivityEntity.UserId), nameof(UserActivityEntity.Type), nameof(UserActivityEntity.Description),
            nameof(UserActivityEntity.EntityType), nameof(UserActivityEntity.EntityId), nameof(UserActivityEntity.ActorIsAdmin),
            nameof(UserActivityEntity.OccurredAtUtc), nameof(UserActivityEntity.IsDeleted)
        ];
        foreach (var name in frozen) b.Property(name).Metadata.SetAfterSaveBehavior(PropertySaveBehavior.Throw);
    }
}