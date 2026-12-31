using Hafiz.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hafiz.Infrastructure.Data.Configurations.Points;

public class StudentSeasonPointsConfiguration : IEntityTypeConfiguration<StudentSeasonPoints>
{
    public void Configure(EntityTypeBuilder<StudentSeasonPoints> entity)
    {
        entity
            .HasOne(sp => sp.Institute)
            .WithMany()
            .HasForeignKey(sp => sp.InstituteId)
            .OnDelete(DeleteBehavior.Restrict);

        entity
            .HasOne(sp => sp.Season)
            .WithMany(s => s.Standings)
            .HasForeignKey(sp => sp.SeasonId)
            .OnDelete(DeleteBehavior.Restrict);

        entity
            .HasOne(sp => sp.Student)
            .WithMany()
            .HasForeignKey(sp => sp.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.Property(sp => sp.SeasonPoints).HasPrecision(12, 2);
        entity.Property(sp => sp.ConcurrencyStamp).IsConcurrencyToken();

        entity
            .HasIndex(sp => new { sp.SeasonId, sp.StudentId })
            .IsUnique()
            .HasDatabaseName("IX_StudentSeasonPoints_Season_Student");

        // Covering index aligned with deterministic leaderboard sort order
        entity
            .HasIndex(sp => new
            {
                sp.InstituteId,
                sp.SeasonId,
                sp.SeasonPoints,
                sp.EarnedTransactionsCount,
                sp.LastActivityAtUtc,
                sp.StudentId,
            })
            .HasDatabaseName("IX_StudentSeasonPoints_LeaderboardOrder");
    }
}
