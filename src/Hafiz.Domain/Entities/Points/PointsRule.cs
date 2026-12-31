using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Hafiz.Domain.Common;
using Hafiz.Domain.Enums;
using Hafiz.Models;

namespace Hafiz.Domain.Entities;

/// <summary>
/// Institute-configurable rule defining how and when an activity awards or deducts points.
/// Soft-deleted so historical ledger transactions retain referential integrity.
/// </summary>
public class PointsRule : ISoftDeletable
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid InstituteId { get; set; }

    [ForeignKey(nameof(InstituteId))]
    public Institute Institute { get; set; } = null!;

    [Required]
    [StringLength(150, MinimumLength = 2)]
    public string Name { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Description { get; set; }

    [Required]
    public PointsActivityCategory Category { get; set; }

    [Required]
    public PointsActivityType ActivityType { get; set; }

    /// <summary>
    /// Optional code allowing administrators to define custom activities without code changes.
    /// </summary>
    [StringLength(64)]
    public string? CustomActivityCode { get; set; }

    [Required]
    public PointsCalculationUnit CalculationUnit { get; set; } = PointsCalculationUnit.Fixed;

    /// <summary>
    /// Points awarded (positive), deducted (negative), or neutral (0, e.g. excused absence).
    /// </summary>
    [Column(TypeName = "decimal(10,2)")]
    public decimal PointsValue { get; set; }

    /// <summary>
    /// Minimum quantity required to qualify (e.g., min pages memorized or consecutive days for streak).
    /// </summary>
    [Column(TypeName = "decimal(10,2)")]
    public decimal? MinimumQuantity { get; set; }

    /// <summary>
    /// Optional rolling period window in days (e.g., 7 days for full attendance week).
    /// </summary>
    public int? ThresholdPeriodDays { get; set; }

    /// <summary>
    /// Optional quality condition reusing the existing AssignmentStatus evaluation scale.
    /// </summary>
    public AssignmentStatus? RequiredQuality { get; set; }

    /// <summary>
    /// Optional minimum exam score percentage required to qualify.
    /// </summary>
    [Column(TypeName = "decimal(5,2)")]
    public decimal? MinimumScore { get; set; }

    /// <summary>
    /// Optional maximum points this rule may award in a single activity/session.
    /// </summary>
    [Column(TypeName = "decimal(10,2)")]
    public decimal? MaxPointsPerSession { get; set; }

    /// <summary>
    /// Optional maximum points this rule may award to a student within a single calendar day.
    /// </summary>
    [Column(TypeName = "decimal(10,2)")]
    public decimal? MaxPointsPerDay { get; set; }

    [Required]
    public PointsAwardTrigger TriggerTiming { get; set; } = PointsAwardTrigger.OnActivityCompleted;

    public bool IsActive { get; set; } = true;

    public DateTime? EffectiveFromUtc { get; set; }

    public DateTime? EffectiveToUtc { get; set; }

    public int Priority { get; set; } = 0;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid? CreatedByUserId { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public Guid? UpdatedByUserId { get; set; }

    // ISoftDeletable
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
}
