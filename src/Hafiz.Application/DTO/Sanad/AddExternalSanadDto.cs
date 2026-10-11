using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using Hafiz.Domain.Enums;

namespace Hafiz.Application.DTO.Sanad;

public class AddExternalSanadDto
{
    [Required]
    public Guid StudentId { get; set; }

    [Required]
    public Guid RiwayaId { get; set; }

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

    [Required(ErrorMessage = "اسم الشيخ المجيز مطلوب للسند الخارجي")]
    [StringLength(200)]
    public string ExternalMujizName { get; set; } = string.Empty;

    public DateTime GrantedAt { get; set; } = DateTime.UtcNow;

    [StringLength(50)]
    public string? GrantedAtHijri { get; set; }

    [StringLength(150)]
    public string? GrantPlace { get; set; }

    [Range(0, 100)]
    public decimal? FinalScore { get; set; }

    [StringLength(500)]
    public string? AttachmentUrl { get; set; }

    public List<SanadChainLinkDto> Links { get; set; } = new();
}
