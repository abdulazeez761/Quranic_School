using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Hafiz.Models;

namespace Hafiz.Domain.Entities;

/// <summary>
/// Persisted student balance projection kept atomically consistent with StudentPointsTransactions.
/// The transaction ledger remains the authoritative audit source of truth.
/// </summary>
public class StudentPointsBalance
{
    [Key, ForeignKey(nameof(Student))]
    public Guid StudentId { get; set; }

    [Required]
    public Guid InstituteId { get; set; }

    [ForeignKey(nameof(InstituteId))]
    public Institute Institute { get; set; } = null!;

    [Column(TypeName = "decimal(12,2)")]
    public decimal LifetimePoints { get; set; } = 0m;

    [Column(TypeName = "decimal(12,2)")]
    public decimal AvailablePoints { get; set; } = 0m;

    public int TotalEarnedTransactionsCount { get; set; } = 0;

    public DateTime UpdatedAtUtc { get; set; } = DateTime.UtcNow;

    /// <summary>
    /// Optimistic concurrency token rotated on every balance mutation.
    /// </summary>
    [ConcurrencyCheck]
    public Guid ConcurrencyStamp { get; set; } = Guid.NewGuid();

    public Student Student { get; set; } = null!;
}
