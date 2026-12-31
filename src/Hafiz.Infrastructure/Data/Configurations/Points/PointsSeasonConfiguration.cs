using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hafiz.Infrastructure.Data.Configurations.Points;

public class PointsSeasonConfiguration : IEntityTypeConfiguration<PointsSeason>
{
    public void Configure(EntityTypeBuilder<PointsSeason> entity)
    {
        entity.HasQueryFilter(s => !s.IsDeleted);

        entity
            .HasOne(s => s.Institute)
            .WithMany()
            .HasForeignKey(s => s.InstituteId)
            .OnDelete(DeleteBehavior.Restrict);

        // Enforce at most one Active season per institute at the database level
        entity
            .HasIndex(s => new { s.InstituteId, s.Status })
            .IsUnique()
            .HasFilter($"[IsDeleted] = 0 AND [Status] = {(int)PointsSeasonStatus.Active}")
            .HasDatabaseName("IX_PointsSeasons_Institute_SingleActive");

        entity
            .HasIndex(s => new { s.InstituteId, s.StartDateUtc, s.EndDateUtc })
            .HasDatabaseName("IX_PointsSeasons_Institute_DateRange");
    }
}
