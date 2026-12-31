using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Hafiz.Domain.Enums;
using Hafiz.Models;

namespace Hafiz.Domain.Entities;

/// <summary>
/// Auditable redemption request capturing immutable snapshots of reward name and points cost,
/// linked to its hold and optional refund ledger transactions.
/// </summary>
public class RewardRedemption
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

    [Required]
    public Guid RewardId { get; set; }

    [ForeignKey(nameof(RewardId))]
    public Reward Reward { get; set; } = null!;

    [Required]
    [StringLength(150)]
    public string RewardNameSnapshot { get; set; } = string.Empty;

    [Column(TypeName = "decimal(10,2)")]
    public decimal PointsCostSnapshot { get; set; }

    [Range(1, 100)]
    public int Quantity { get; set; } = 1;

    [Column(TypeName = "decimal(12,2)")]
    public decimal TotalPointsDeducted { get; set; }

    [Required]
    public RewardRedemptionStatus Status { get; set; } = RewardRedemptionStatus.Pending;

    [StringLength(500)]
    public string? StudentNotes { get; set; }

    [StringLength(500)]
    public string? AdminNotes { get; set; }

    [StringLength(500)]
    public string? RejectionReason { get; set; }

    public Guid? HoldTransactionId { get; set; }

    [ForeignKey(nameof(HoldTransactionId))]
    public StudentPointsTransaction? HoldTransaction { get; set; }

    public Guid? RefundTransactionId { get; set; }

    [ForeignKey(nameof(RefundTransactionId))]
    public StudentPointsTransaction? RefundTransaction { get; set; }

    [Required]
    public DateTime RequestedAtUtc { get; set; } = DateTime.UtcNow;

    public DateTime? ReviewedAtUtc { get; set; }
    public Guid? ReviewedByUserId { get; set; }

    [ForeignKey(nameof(ReviewedByUserId))]
    public User? ReviewedByUser { get; set; }

    public DateTime? RedeemedAtUtc { get; set; }
    public Guid? FulfilledByUserId { get; set; }

    [ForeignKey(nameof(FulfilledByUserId))]
    public User? FulfilledByUser { get; set; }

    public DateTime? CancelledAtUtc { get; set; }

    [ConcurrencyCheck]
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();
}
