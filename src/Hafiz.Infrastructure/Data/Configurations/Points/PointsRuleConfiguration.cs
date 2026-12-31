using Hafiz.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hafiz.Infrastructure.Data.Configurations.Points;

public class PointsRuleConfiguration : IEntityTypeConfiguration<PointsRule>
{
    public void Configure(EntityTypeBuilder<PointsRule> entity)
    {
        entity.HasQueryFilter(r => !r.IsDeleted);

        entity
            .HasOne(r => r.Institute)
            .WithMany()
            .HasForeignKey(r => r.InstituteId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.Property(r => r.PointsValue).HasPrecision(10, 2);
        entity.Property(r => r.MinimumQuantity).HasPrecision(10, 2);
        entity.Property(r => r.MinimumScore).HasPrecision(5, 2);
        entity.Property(r => r.MaxPointsPerSession).HasPrecision(10, 2);
        entity.Property(r => r.MaxPointsPerDay).HasPrecision(10, 2);

        entity
            .HasIndex(r => new
            {
                r.InstituteId,
                r.Category,
                r.IsActive,
            })
            .HasDatabaseName("IX_PointsRules_Institute_Category_Active");

        entity
            .HasIndex(r => new
            {
                r.InstituteId,
                r.ActivityType,
                r.IsActive,
            })
            .HasDatabaseName("IX_PointsRules_Institute_ActivityType_Active");
    }
}
