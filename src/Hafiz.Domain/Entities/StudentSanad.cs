using System;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Hafiz.Domain.Common;
using Hafiz.Domain.Enums;
using Hafiz.Models;

namespace Hafiz.Domain.Entities;

public class StudentSanad : ISoftDeletable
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
    public StudentSanadSource Source { get; set; } = StudentSanadSource.EarnedInSystem;

    // Optional track link (null for external sanads)
    public Guid? TrackId { get; set; }

    [ForeignKey(nameof(TrackId))]
    public StudentSanadTrack? Track { get; set; }

    // Granted details
    [Required]
    public Guid RiwayaId { get; set; }

    [ForeignKey(nameof(RiwayaId))]
    public QuranRiwaya? Riwaya { get; set; }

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

    // Grantor
    public Guid? MujizTeacherId { get; set; }

    [ForeignKey(nameof(MujizTeacherId))]
    public Teacher? MujizTeacher { get; set; }

    [StringLength(200)]
    public string? ExternalMujizName { get; set; }

    public Guid? SanadChainId { get; set; }

    [ForeignKey(nameof(SanadChainId))]
    public SanadChain? SanadChain { get; set; }

    // Serialized snapshot of the chain links at the time of granting
    public string? ChainSnapshotJson { get; set; }

    // Dates and location
    public DateTime GrantedAt { get; set; } = DateTime.UtcNow;

    [StringLength(50)]
    public string? GrantedAtHijri { get; set; }

    [StringLength(150)]
    public string? GrantPlace { get; set; }

    [Column(TypeName = "decimal(5,2)")]
    public decimal? FinalScore { get; set; }

    // Linked certificate (if issued)
    public Guid? CertificateId { get; set; }

    [ForeignKey(nameof(CertificateId))]
    public Certificate? Certificate { get; set; }

    // Status
    [Required]
    public StudentSanadStatus Status { get; set; } = StudentSanadStatus.Active;

    public DateTime? RevokedAt { get; set; }

    public Guid? RevokedBy { get; set; }

    [ForeignKey(nameof(RevokedBy))]
    public User? RevokedByUser { get; set; }

    [StringLength(500)]
    public string? RevokeReason { get; set; }

    [StringLength(500)]
    public string? AttachmentUrl { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    public Guid? CreatedBy { get; set; }

    // Implementation of ISoftDeletable
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }
}
