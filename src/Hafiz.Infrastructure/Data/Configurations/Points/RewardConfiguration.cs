using Hafiz.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hafiz.Infrastructure.Data.Configurations.Points;

public class RewardConfiguration : IEntityTypeConfiguration<Reward>
{
    public void Configure(EntityTypeBuilder<Reward> entity)
    {
        entity.HasQueryFilter(r => !r.IsDeleted);

        entity
            .HasOne(r => r.Institute)
            .WithMany()
            .HasForeignKey(r => r.InstituteId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.Property(r => r.PointsCost).HasPrecision(10, 2);
        entity.Property(r => r.ConcurrencyStamp).IsConcurrencyToken();

        entity
            .HasIndex(r => new { r.InstituteId, r.IsActive, r.DisplayOrder })
            .HasDatabaseName("IX_Rewards_Institute_Active_Order");
    }
}
