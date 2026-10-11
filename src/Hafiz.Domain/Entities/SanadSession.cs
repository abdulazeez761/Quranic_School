using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Hafiz.Domain.Common;
using Hafiz.Domain.Enums;
using Hafiz.Models;

namespace Hafiz.Domain.Entities;

public class SanadSession : IQuranRange, ISoftDeletable
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid TrackId { get; set; }

    [ForeignKey(nameof(TrackId))]
    public StudentSanadTrack? Track { get; set; }

    [Required]
    public Guid StudentId { get; set; }

    [ForeignKey(nameof(StudentId))]
    public Student? Student { get; set; }

    [Required]
    public Guid ClassId { get; set; }

    [ForeignKey(nameof(ClassId))]
    public Class? Class { get; set; }

    [Required]
    public Guid TeacherId { get; set; }

    [ForeignKey(nameof(TeacherId))]
    public Teacher? Teacher { get; set; }

    // IQuranRange properties
    [Required]
    public DateTime AssignedDate { get; set; } = DateTime.Now;

    [Column(TypeName = "decimal(6,2)")]
    [Range(0.01, 9999)]
    public decimal? Amount { get; set; }

    public WirdUnit? AmountUnit { get; set; } = WirdUnit.Pages;

    [Column(TypeName = "decimal(5,2)")]
    public decimal? EquivalentPages { get; set; }

    public Surah? FromSurah { get; set; }

    [StringLength(10)]
    public string? FromAyah { get; set; }

    public Surah? ToSurah { get; set; }

    public int? ToAyah { get; set; }

    [Required]
    public AssignmentStatus Status { get; set; } = AssignmentStatus.excellent;

    public bool IsCompleted { get; set; } = true;

    public bool IsUpcoming { get; set; } = false;

    [StringLength(500)]
    public string? Note { get; set; }

    // Sanad-specific properties
    public int MajorMistakes { get; set; } = 0; // لحن جلي

    public int MinorMistakes { get; set; } = 0; // لحن خفي

    public int Prompts { get; set; } = 0; // فتح وترديد

    [Required]
    public SanadSessionResult Result { get; set; } = SanadSessionResult.Accepted;

    [StringLength(500)]
    public string? ContinuityOverrideReason { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Implementation of ISoftDeletable
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
}
