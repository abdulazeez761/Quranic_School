using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hafiz.Infrastructure.Data.Configurations.Points;

public class StudentPointsTransactionConfiguration : IEntityTypeConfiguration<StudentPointsTransaction>
{
    public void Configure(EntityTypeBuilder<StudentPointsTransaction> entity)
    {
        entity
            .HasOne(t => t.Institute)
            .WithMany()
            .HasForeignKey(t => t.InstituteId)
            .OnDelete(DeleteBehavior.Restrict);

        entity
            .HasOne(t => t.Student)
            .WithMany()
            .HasForeignKey(t => t.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        entity
            .HasOne(t => t.Season)
            .WithMany()
            .HasForeignKey(t => t.SeasonId)
            .OnDelete(DeleteBehavior.Restrict);

        entity
            .HasOne(t => t.AppliedRule)
            .WithMany()
            .HasForeignKey(t => t.AppliedRuleId)
            .OnDelete(DeleteBehavior.Restrict);

        entity
            .HasOne(t => t.ReversedTransaction)
            .WithMany()
            .HasForeignKey(t => t.ReversedTransactionId)
            .OnDelete(DeleteBehavior.Restrict);

        entity
            .HasOne(t => t.PerformedByUser)
            .WithMany()
            .HasForeignKey(t => t.PerformedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.Property(t => t.Points).HasPrecision(12, 2);
        entity.Property(t => t.LifetimeDelta).HasPrecision(12, 2);
        entity.Property(t => t.AvailableDelta).HasPrecision(12, 2);
        entity.Property(t => t.SeasonDelta).HasPrecision(12, 2);
        entity.Property(t => t.QuantitySnapshot).HasPrecision(10, 2);

        // Strict globally unique idempotency constraint
        entity
            .HasIndex(t => t.IdempotencyKey)
            .IsUnique()
            .HasDatabaseName("IX_StudentPointsTransactions_IdempotencyKey");

        // Database-level duplicate prevention for active automatic awards/deductions on the same source entity + rule
        entity
            .HasIndex(t => new
            {
                t.InstituteId,
                t.StudentId,
                t.SourceType,
                t.SourceEntityId,
                t.ActivityType,
                t.AppliedRuleId,
            })
            .IsUnique()
            .HasFilter(
                $"[IsReversed] = 0 AND [SourceEntityId] IS NOT NULL AND [TransactionKind] IN ({(int)PointsTransactionKind.ActivityAward}, {(int)PointsTransactionKind.ActivityDeduction})"
            )
            .HasDatabaseName("IX_StudentPointsTransactions_ActiveSourceRuleUnique");

        // Student history & reconciliation queries
        entity
            .HasIndex(t => new { t.InstituteId, t.StudentId, t.CreatedAtUtc })
            .HasDatabaseName("IX_StudentPointsTransactions_Institute_Student_Created");

        // Source lookup for idempotent reconciliation & reversal
        entity
            .HasIndex(t => new { t.InstituteId, t.SourceType, t.SourceEntityId, t.IsReversed })
            .HasDatabaseName("IX_StudentPointsTransactions_SourceLookup");

        // Category-filtered leaderboard & daily cap aggregation queries
        entity
            .HasIndex(t => new { t.InstituteId, t.SeasonId, t.Category, t.StudentId })
            .HasDatabaseName("IX_StudentPointsTransactions_Season_Category_Student");

        entity
            .HasIndex(t => new { t.InstituteId, t.StudentId, t.AppliedRuleId, t.OccurredAtUtc })
            .HasDatabaseName("IX_StudentPointsTransactions_DailyCapLookup");
    }
}
