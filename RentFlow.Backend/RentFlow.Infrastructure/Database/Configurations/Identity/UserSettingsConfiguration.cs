using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using RentFlow.Domain.Entities;
using RentFlow.Domain.Entities.Identity;

namespace RentFlow.Infrastructure.Database.Configurations.Identity;

public class UserSettingsConfiguration : IEntityTypeConfiguration<UserSettingsEntity>
{
    public void Configure(EntityTypeBuilder<UserSettingsEntity> b)
    {
        b.ToTable("UserSettings");

        b.Property(x => x.ListView).HasConversion<string>().HasMaxLength(20);

        b.HasOne(x => x.User).WithMany()
            .HasForeignKey(x => x.UserId).OnDelete(DeleteBehavior.Restrict);
        b.HasOne(x => x.PreferredCurrency).WithMany()
            .HasForeignKey(x => x.PreferredCurrencyId).OnDelete(DeleteBehavior.Restrict);

        b.HasIndex(x => x.UserId).IsUnique().HasFilter("[IsDeleted] = 0");
    }
}