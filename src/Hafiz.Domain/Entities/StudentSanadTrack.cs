using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Hafiz.Domain.Common;
using Hafiz.Domain.Enums;
using Hafiz.Models;

namespace Hafiz.Domain.Entities;

public class StudentSanadTrack : ISoftDeletable
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid InstituteId { get; set; }

    [ForeignKey(nameof(InstituteId))]
    public Institute? Institute { get; set; }

    [Required]
    public Guid StudentId { get; set; }

    [ForeignKey(nameof(StudentId))]
    public Student? Student { get; set; }

    [Required]
    public Guid ClassId { get; set; }

    [ForeignKey(nameof(ClassId))]
    public Class? Class { get; set; }

    [Required]
    public Guid MujizTeacherId { get; set; }

    [ForeignKey(nameof(MujizTeacherId))]
    public Teacher? MujizTeacher { get; set; }

    [Required]
    public Guid RiwayaId { get; set; }

    [ForeignKey(nameof(RiwayaId))]
    public QuranRiwaya? Riwaya { get; set; }

    public Guid? IntendedChainId { get; set; }

    [ForeignKey(nameof(IntendedChainId))]
    public SanadChain? IntendedChain { get; set; }

    [Required]
    public SanadTrackType TrackType { get; set; } = SanadTrackType.Sanad;

    [Required]
    public RecitationMode RecitationMode { get; set; } = RecitationMode.FromMemory;

    public IjazaKind? IjazaKind { get; set; }

    [Required]
    public SanadScope Scope { get; set; } = SanadScope.FullQuran;

    [Range(1, 30)]
    public int? FromJuz { get; set; }

    [Range(1, 30)]
    public int? ToJuz { get; set; }

    // Progress columns
    [Column(TypeName = "decimal(6,2)")]
    public decimal TotalPages { get; set; } = 604m;

    [Column(TypeName = "decimal(6,2)")]
    public decimal CompletedPages { get; set; } = 0m;

    public Surah? LastSurah { get; set; }

    public int? LastAyah { get; set; }

    // State
    [Required]
    public SanadTrackStatus Status { get; set; } = SanadTrackStatus.Active;

    public DateTime StartedAt { get; set; } = DateTime.UtcNow;

    public DateTime? CompletedAt { get; set; }

    [StringLength(500)]
    public string? PausedReason { get; set; }

    // Implementation of ISoftDeletable
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }

    // Navigations
    public ICollection<SanadSession> Sessions { get; set; } = new List<SanadSession>();
    public ICollection<SanadEvaluation> Evaluations { get; set; } = new List<SanadEvaluation>();
    public StudentSanad? ResultingSanad { get; set; }
}
