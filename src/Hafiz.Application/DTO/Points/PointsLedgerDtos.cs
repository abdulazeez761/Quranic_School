using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Hafiz.Domain.Enums;

namespace Hafiz.Application.DTO.Points;

public class StudentPointsBalanceDto
{
    public Guid StudentId { get; set; }
    public Guid InstituteId { get; set; }
    public decimal LifetimePoints { get; set; }
    public decimal AvailablePoints { get; set; }
    public decimal SeasonPoints { get; set; }
    public Guid? ActiveSeasonId { get; set; }
    public string? ActiveSeasonName { get; set; }
    public int? CurrentSeasonRank { get; set; }
    public int TotalEarnedTransactionsCount { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
}

public class StudentPointsTransactionDto
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public Guid? SeasonId { get; set; }
    public string? SeasonName { get; set; }
    public PointsActivityCategory Category { get; set; }
    public PointsActivityType ActivityType { get; set; }
    public PointsTransactionKind TransactionKind { get; set; }
    public decimal Points { get; set; }
    public decimal LifetimeDelta { get; set; }
    public decimal AvailableDelta { get; set; }
    public decimal SeasonDelta { get; set; }
    public string Description { get; set; } = string.Empty;
    public string? Reason { get; set; }
    public PointsSourceType SourceType { get; set; }
    public Guid? SourceEntityId { get; set; }
    public string? AppliedRuleName { get; set; }
    public decimal? QuantitySnapshot { get; set; }
    public PointsCalculationUnit? UnitSnapshot { get; set; }
    public bool IsReversed { get; set; }
    public Guid? ReversedTransactionId { get; set; }
    public DateTime OccurredAtUtc { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public string? PerformedByName { get; set; }
}

public class PointsTransactionFilterDto
{
    public Guid? StudentId { get; set; }
    public Guid? SeasonId { get; set; }
    public PointsActivityCategory? Category { get; set; }
    public PointsTransactionKind? Kind { get; set; }
    public DateTime? FromUtc { get; set; }
    public DateTime? ToUtc { get; set; }
    public bool IncludeReversed { get; set; } = true;
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}

public class ManualPointsAdjustmentDto
{
    [Required(ErrorMessage = "يجب اختيار الطالب.")]
    public Guid StudentId { get; set; }

    /// <summary>
    /// Positive to award points, negative to deduct points. Cannot be zero.
    /// </summary>
    [Required(ErrorMessage = "قيمة النقاط مطلوبة.")]
    [Range(-100000, 100000, ErrorMessage = "قيمة النقاط خارج النطاق المسموح.")]
    public decimal Amount { get; set; }

    [Required(ErrorMessage = "سبب التعديل اليدوي مطلوب.")]
    [StringLength(500, MinimumLength = 3, ErrorMessage = "يرجى كتابة سبب واضح للتعديل (3 إلى 500 حرف).")]
    public string Reason { get; set; } = string.Empty;

    /// <summary>
    /// Whether this adjustment should count toward the active competition season leaderboard.
    /// </summary>
    public bool IncludeInActiveSeason { get; set; } = true;
}

public class RecordCustomActivityAwardDto
{
    [Required(ErrorMessage = "يجب اختيار الطالب.")]
    public Guid StudentId { get; set; }

    [Required(ErrorMessage = "يجب اختيار القاعدة.")]
    public Guid RuleId { get; set; }

    [Range(0.01, 100000, ErrorMessage = "الكمية يجب أن تكون أكبر من 0.")]
    public decimal Quantity { get; set; } = 1m;

    [StringLength(300)]
    public string? Description { get; set; }

    [StringLength(500)]
    public string? Notes { get; set; }
}

public class PointsDashboardSummaryDto
{
    public bool IsPointsSystemEnabled { get; set; }
    public Guid? ActiveSeasonId { get; set; }
    public string? ActiveSeasonName { get; set; }
    public DateTime? ActiveSeasonStartUtc { get; set; }
    public DateTime? ActiveSeasonEndUtc { get; set; }
    public decimal TotalSeasonPointsAwarded { get; set; }
    public decimal TotalAvailablePointsInCirculation { get; set; }
    public int ActiveRulesCount { get; set; }
    public int ActiveRewardsCount { get; set; }
    public int PendingRedemptionsCount { get; set; }
    public int ParticipatingStudentsCount { get; set; }
    public List<StudentPointsTransactionDto> RecentTransactions { get; set; } = new();
}
