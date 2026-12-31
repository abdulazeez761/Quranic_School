using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace Hafiz.Infrastructure.Data.Configurations.Points;

public class InstitutePointsSettingsConfiguration : IEntityTypeConfiguration<InstitutePointsSettings>
{
    public void Configure(EntityTypeBuilder<InstitutePointsSettings> entity)
    {
        entity.HasKey(s => s.InstituteId);
        entity.HasQueryFilter(s => !s.Institute.IsDeleted);

        entity
            .HasOne(s => s.Institute)
            .WithOne()
            .HasForeignKey<InstitutePointsSettings>(s => s.InstituteId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.OwnsOne(
            s => s.Engine,
            owned =>
            {
                owned.Property(p => p.IsEnabled).HasDefaultValue(true);
                owned.Property(p => p.AllowNegativeBalance).HasDefaultValue(false);
                owned.Property(p => p.ExpirationPolicy).HasDefaultValue(PointsExpirationPolicy.NeverExpire);
                owned.Property(p => p.RoundingDecimals).HasDefaultValue(2);
            }
        );

        entity.OwnsOne(
            s => s.Season,
            owned =>
            {
                owned.Property(p => p.DefaultDurationMonths).HasDefaultValue(3);
                owned.Property(p => p.AutoCreateNextSeason).HasDefaultValue(true);
                owned.Property(p => p.SeasonNamePrefix).HasMaxLength(80).HasDefaultValue("الموسم");
            }
        );

        entity.OwnsOne(
            s => s.Leaderboard,
            owned =>
            {
                owned.Property(p => p.IsEnabled).HasDefaultValue(true);
                owned.Property(p => p.PublicAccessEnabled).HasDefaultValue(false);
                owned.Property(p => p.PublicAccessToken).HasMaxLength(64);
                owned.Property(p => p.PublicDisplayNameMode)
                    .HasDefaultValue(LeaderboardDisplayNameMode.FullName)
                    .HasSentinel((LeaderboardDisplayNameMode)0);
                owned.Property(p => p.PublicTopCount).HasDefaultValue(20);
                owned.Property(p => p.ShowAchievementsOnPublic).HasDefaultValue(true);

                owned
                    .HasIndex(p => p.PublicAccessToken)
                    .IsUnique()
                    .HasFilter("[Leaderboard_PublicAccessToken] IS NOT NULL")
                    .HasDatabaseName("IX_InstitutePointsSettings_PublicAccessToken");
            }
        );
    }
}
