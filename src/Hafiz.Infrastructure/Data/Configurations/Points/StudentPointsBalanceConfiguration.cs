using Hafiz.Domain.Entities;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hafiz.Infrastructure.Data.Configurations.Points;

public class StudentPointsBalanceConfiguration : IEntityTypeConfiguration<StudentPointsBalance>
{
    public void Configure(EntityTypeBuilder<StudentPointsBalance> entity)
    {
        entity.HasKey(b => b.StudentId);

        entity
            .HasOne(b => b.Student)
            .WithOne()
            .HasForeignKey<StudentPointsBalance>(b => b.StudentId)
            .OnDelete(DeleteBehavior.Restrict);

        entity
            .HasOne(b => b.Institute)
            .WithMany()
            .HasForeignKey(b => b.InstituteId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.Property(b => b.LifetimePoints).HasPrecision(12, 2);
        entity.Property(b => b.AvailablePoints).HasPrecision(12, 2);
        entity.Property(b => b.ConcurrencyStamp).IsConcurrencyToken();

        entity
            .HasIndex(b => new { b.InstituteId, b.AvailablePoints })
            .HasDatabaseName("IX_StudentPointsBalances_Institute_Available");
    }
}
