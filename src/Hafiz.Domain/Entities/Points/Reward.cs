using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Hafiz.Domain.Common;

namespace Hafiz.Domain.Entities;

/// <summary>
/// Institute-owned catalog item that students can redeem using available points.
/// </summary>
public class Reward : ISoftDeletable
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

    [StringLength(1000)]
    public string? Description { get; set; }

    [StringLength(300)]
    public string? ImageUrl { get; set; }

    [Column(TypeName = "decimal(10,2)")]
    [Range(0.01, 1000000)]
    public decimal PointsCost { get; set; }

    [Range(0, int.MaxValue)]
    public int AvailableQuantity { get; set; }

    public int TotalRedeemedCount { get; set; } = 0;

    public bool IsUnlimitedStock { get; set; } = false;

    public bool IsActive { get; set; } = true;

    public int DisplayOrder { get; set; } = 0;

    public DateTime CreatedAtUtc { get; set; } = DateTime.UtcNow;
    public Guid? CreatedByUserId { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
    public Guid? UpdatedByUserId { get; set; }

    [ConcurrencyCheck]
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();

    public ICollection<RewardRedemption> Redemptions { get; set; } = new List<RewardRedemption>();

    // ISoftDeletable
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
}
