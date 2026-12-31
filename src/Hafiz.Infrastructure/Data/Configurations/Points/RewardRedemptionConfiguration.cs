using Hafiz.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hafiz.Infrastructure.Data.Configurations.Points;

public class RewardRedemptionConfiguration : IEntityTypeConfiguration<RewardRedemption>
{
    public void Configure(EntityTypeBuilder<RewardRedemption> entity)
    {
        entity
            .HasOne(r => r.Institute)
            .WithMany()
            .HasForeignKey(r => r.InstituteId)
            .OnDelete(DeleteBehavior.Restrict);

        entity
            .HasOne(r => r.Student)
            .WithMany()
            .HasForeignKey(r => r.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        entity
            .HasOne(r => r.Reward)
            .WithMany(rw => rw.Redemptions)
            .HasForeignKey(r => r.RewardId)
            .OnDelete(DeleteBehavior.Restrict);

        entity
            .HasOne(r => r.HoldTransaction)
            .WithMany()
            .HasForeignKey(r => r.HoldTransactionId)
            .OnDelete(DeleteBehavior.Restrict);

        entity
            .HasOne(r => r.RefundTransaction)
            .WithMany()
            .HasForeignKey(r => r.RefundTransactionId)
            .OnDelete(DeleteBehavior.Restrict);

        entity
            .HasOne(r => r.ReviewedByUser)
            .WithMany()
            .HasForeignKey(r => r.ReviewedByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        entity
            .HasOne(r => r.FulfilledByUser)
            .WithMany()
            .HasForeignKey(r => r.FulfilledByUserId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.Property(r => r.PointsCostSnapshot).HasPrecision(10, 2);
        entity.Property(r => r.TotalPointsDeducted).HasPrecision(12, 2);
        entity.Property(r => r.ConcurrencyStamp).IsConcurrencyToken();

        entity
            .HasIndex(r => new { r.InstituteId, r.Status, r.RequestedAtUtc })
            .HasDatabaseName("IX_RewardRedemptions_Institute_Status_Date");

        entity
            .HasIndex(r => new { r.StudentId, r.RequestedAtUtc })
            .HasDatabaseName("IX_RewardRedemptions_Student_Date");
    }
}
