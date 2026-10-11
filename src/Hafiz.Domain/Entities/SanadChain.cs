using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Hafiz.Domain.Common;
using Hafiz.Domain.Enums;
using Hafiz.Models;

namespace Hafiz.Domain.Entities;

public class SanadChain : ISoftDeletable
{
    [Key]
    public Guid Id { get; set; } = Guid.NewGuid();

    [Required]
    public Guid InstituteId { get; set; }

    [ForeignKey(nameof(InstituteId))]
    public Institute? Institute { get; set; }

    // Sheikh who holds the chain (Mujiz). Nullable for institute library chains.
    public Guid? TeacherId { get; set; }

    [ForeignKey(nameof(TeacherId))]
    public Teacher? Teacher { get; set; }

    [Required]
    public Guid RiwayaId { get; set; }

    [ForeignKey(nameof(RiwayaId))]
    public QuranRiwaya? Riwaya { get; set; }

    [Required]
    public SanadTrackType TrackType { get; set; } = SanadTrackType.Sanad;

    public IjazaKind? IjazaKind { get; set; }

    [Required]
    public RecitationMode RecitationMode { get; set; } = RecitationMode.FromMemory;

    [Required]
    [StringLength(250)]
    public string Title { get; set; } = string.Empty;

    public bool IsVerified { get; set; } = false;

    public Guid? VerifiedBy { get; set; }

    [ForeignKey(nameof(VerifiedBy))]
    public User? VerifiedByUser { get; set; }

    public DateTime? VerifiedAt { get; set; }

    [StringLength(500)]
    public string? AttachmentUrl { get; set; }

    // If chain was created from a graduate student who became a Mujiz
    public Guid? SourceStudentSanadId { get; set; }

    public DateTime CreatedAt { get; set; } = DateTime.UtcNow;

    // Implementation of ISoftDeletable
    public bool IsDeleted { get; set; } = false;
    public DateTime? DeletedAt { get; set; }
    public Guid? DeletedBy { get; set; }

    // Ordered links in the chain
    public ICollection<SanadChainLink> Links { get; set; } = new List<SanadChainLink>();
}
