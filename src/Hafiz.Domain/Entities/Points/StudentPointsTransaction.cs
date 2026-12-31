using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Hafiz.Domain.Enums;
using Hafiz.Models;

namespace Hafiz.Domain.Entities;

/// <summary>
/// Immutable financial-style ledger entry recording every point movement.
/// Transactions are never deleted; corrections are recorded via Reversal entries.
/// </summary>
public class StudentPointsTransaction
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid InstituteId { get; set; }

    [ForeignKey(nameof(InstituteId))]
    public Institute Institute { get; set; } = null!;

    [Required]
    public Guid StudentId { get; set; }

    [ForeignKey(nameof(StudentId))]
    public Student Student { get; set; } = null!;

    public Guid? SeasonId { get; set; }

    [ForeignKey(nameof(SeasonId))]
    public PointsSeason? Season { get; set; }

    [Required]
    public PointsActivityCategory Category { get; set; }

    [Required]
    public PointsActivityType ActivityType { get; set; }

    [Required]
    public PointsTransactionKind TransactionKind { get; set; }

    /// <summary>
    /// Signed points applied at transaction time. Never retroactively mutated if rules change.
    /// </summary>
    [Column(TypeName = "decimal(12,2)")]
    public decimal Points { get; set; }

    /// <summary>
    /// Exact contribution to LifetimePoints (enables provable SUM reconciliation).
    /// </summary>
    [Column(TypeName = "decimal(12,2)")]
    public decimal LifetimeDelta { get; set; }

    /// <summary>
    /// Exact contribution to AvailablePoints (enables provable SUM reconciliation).
    /// </summary>
    [Column(TypeName = "decimal(12,2)")]
    public decimal AvailableDelta { get; set; }

    /// <summary>
    /// Exact contribution to SeasonPoints for SeasonId (enables provable SUM reconciliation).
    /// </summary>
    [Column(TypeName = "decimal(12,2)")]
    public decimal SeasonDelta { get; set; }

    [Required]
    [StringLength(300)]
    public string Description { get; set; } = string.Empty;

    [StringLength(500)]
    public string? Reason { get; set; }

    [Required]
    public PointsSourceType SourceType { get; set; }

    public Guid? SourceEntityId { get; set; }

    /// <summary>
    /// Deterministic snapshot of the source activity state at calculation time
    /// so repeated identical events remain idempotent even after rule edits.
    /// </summary>
    [StringLength(160)]
    public string? SourceStateSignature { get; set; }

    public Guid? AppliedRuleId { get; set; }

    [ForeignKey(nameof(AppliedRuleId))]
    public PointsRule? AppliedRule { get; set; }

    [StringLength(150)]
    public string? AppliedRuleNameSnapshot { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    public decimal? QuantitySnapshot { get; set; }

    public PointsCalculationUnit? UnitSnapshot { get; set; }

    /// <summary>
    /// Globally unique idempotency key preventing duplicate ledger inserts.
    /// </summary>
    [Required]
    [StringLength(180)]
    public string IdempotencyKey { get; set; } = string.Empty;

    /// <summary>
    /// True only when an immutable Reversal transaction referencing this row has been recorded.
    /// </summary>
    public bool IsReversed { get; set; } = false;

    public Guid? ReversedTransactionId { get; set; }

    [ForeignKey(nameof(ReversedTransactionId))]
    public StudentPointsTransaction? ReversedTransaction { get; set; }

    [Required]
    public DateTime OccurredAtUtc { get; set; } = DateTime.UtcNow;

    [Required]
    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;

    public Guid? PerformedByUserId { get; set; }

    [ForeignKey(nameof(PerformedByUserId))]
    public User? PerformedByUser { get; set; }
}
