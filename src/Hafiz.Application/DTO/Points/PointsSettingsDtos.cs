using System;
using System.ComponentModel.DataAnnotations;
using Hafiz.Domain.Enums;

namespace Hafiz.Application.DTO.Points;

public sealed record PointsSettingsSnapshot(
    Guid InstituteId,
    bool IsEnabled,
    bool AllowNegativeBalance,
    PointsExpirationPolicy ExpirationPolicy,
    int? ExpirationMonths,
    int RoundingDecimals,
    int DefaultSeasonDurationMonths,
    bool AutoCreateNextSeason,
    string SeasonNamePrefix,
    bool LeaderboardEnabled,
    bool PublicAccessEnabled,
    string? PublicAccessToken,
    LeaderboardDisplayNameMode PublicDisplayNameMode,
    int PublicTopCount,
    bool ShowAchievementsOnPublic,
    DateTime UpdatedAtUtc
);

public class UpdatePointsEngineOptionsDto
{
    public bool IsEnabled { get; set; } = true;
    public bool AllowNegativeBalance { get; set; } = false;
    public PointsExpirationPolicy ExpirationPolicy { get; set; } = PointsExpirationPolicy.NeverExpire;

    [Range(1, 120, ErrorMessage = "مدة انتهاء الصلاحية يجب أن تكون بين 1 و 120 شهراً.")]
    public int? ExpirationMonths { get; set; }

    [Range(0, 2, ErrorMessage = "عدد المنازل العشرية يجب أن يكون بين 0 و 2.")]
    public int RoundingDecimals { get; set; } = 2;
}

public class UpdatePointsSeasonOptionsDto
{
    [Range(1, 24, ErrorMessage = "مدة الموسم يجب أن تكون بين شهر واحد و 24 شهراً.")]
    public int DefaultDurationMonths { get; set; } = 3;

    public bool AutoCreateNextSeason { get; set; } = true;

    [Required(ErrorMessage = "بادئة اسم الموسم مطلوبة.")]
    [StringLength(80, MinimumLength = 2)]
    public string SeasonNamePrefix { get; set; } = "الموسم";
}

public class UpdateLeaderboardOptionsDto
{
    public bool IsEnabled { get; set; } = true;
    public bool PublicAccessEnabled { get; set; } = false;
    public LeaderboardDisplayNameMode PublicDisplayNameMode { get; set; } =
        LeaderboardDisplayNameMode.FullName;

    [Range(5, 100, ErrorMessage = "عدد المراكز المعروضة للعامة يجب أن يكون بين 5 و 100.")]
    public int PublicTopCount { get; set; } = 20;

    public bool ShowAchievementsOnPublic { get; set; } = true;
}
