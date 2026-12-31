using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Hafiz.Domain.Enums;

namespace Hafiz.Domain.Entities;

/// <summary>
/// Per-institute root settings for the Points, Seasons, and Leaderboard module.
/// Grouped into focused owned value objects to avoid a monolithic configuration entity.
/// </summary>
public class InstitutePointsSettings
{
    [Key, ForeignKey(nameof(Institute))]
    public Guid InstituteId { get; set; }

    public PointsEngineOptions Engine { get; set; } = new();
    public PointsSeasonOptions Season { get; set; } = new();
    public LeaderboardOptions Leaderboard { get; set; } = new();

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid? UpdatedByUserId { get; set; }

    public Institute Institute { get; set; } = null!;
}

/// <summary>
/// Core points accounting and balance behavior per institute.
/// </summary>
public class PointsEngineOptions
{
    public bool IsEnabled { get; set; } = true;

    /// <summary>
    /// When false, available balance cannot go below 0 (deductions are capped at 0).
    /// </summary>
    public bool AllowNegativeBalance { get; set; } = false;

    /// <summary>
    /// Explicitly separated from competition season resets.
    /// </summary>
    public PointsExpirationPolicy ExpirationPolicy { get; set; } = PointsExpirationPolicy.NeverExpire;

    [Range(1, 120)]
    public int? ExpirationMonths { get; set; }

    [Range(0, 2)]
    public int RoundingDecimals { get; set; } = 2;
}

/// <summary>
/// Competition season scheduling configuration per institute.
/// </summary>
public class PointsSeasonOptions
{
    [Range(1, 24)]
    public int DefaultDurationMonths { get; set; } = 3;

    public bool AutoCreateNextSeason { get; set; } = true;

    [StringLength(80)]
    public string SeasonNamePrefix { get; set; } = "الموسم";
}

/// <summary>
/// Institute-controlled leaderboard display and secure public sharing settings.
/// </summary>
public class LeaderboardOptions
{
    public bool IsEnabled { get; set; } = true;

    public bool PublicAccessEnabled { get; set; } = false;

    /// <summary>
    /// Cryptographically random token required for read-only public leaderboard access.
    /// </summary>
    [StringLength(64)]
    public string? PublicAccessToken { get; set; }

    public LeaderboardDisplayNameMode PublicDisplayNameMode { get; set; } =
        LeaderboardDisplayNameMode.FullName;

    [Range(5, 100)]
    public int PublicTopCount { get; set; } = 20;

    public bool ShowAchievementsOnPublic { get; set; } = true;
}
