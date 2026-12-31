using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Hafiz.Models;

namespace Hafiz.Domain.Entities;

/// <summary>
/// Per-season student standing projection maintained atomically with ledger writes
/// for O(1) indexed, paginated database-side leaderboard queries across active and historical seasons.
/// </summary>
public class StudentSeasonPoints
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid InstituteId { get; set; }

    [ForeignKey(nameof(InstituteId))]
    public Institute Institute { get; set; } = null!;

    [Required]
    public Guid SeasonId { get; set; }

    [ForeignKey(nameof(SeasonId))]
    public PointsSeason Season { get; set; } = null!;

    [Required]
    public Guid StudentId { get; set; }

    [ForeignKey(nameof(StudentId))]
    public Student Student { get; set; } = null!;

    [Column(TypeName = "decimal(12,2)")]
    public decimal SeasonPoints { get; set; } = 0m;

    public int EarnedTransactionsCount { get; set; } = 0;

    /// <summary>
    /// Count of milestone/bonus/high-achievement awards earned in this season.
    /// </summary>
    public int AchievementsCount { get; set; } = 0;

    public DateTime LastActivityAtUtc { get; set; } = DateTime.UtcNow;

    [ConcurrencyCheck]
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();
}
