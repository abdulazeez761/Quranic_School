using System;
using System.Collections.Generic;
using Hafiz.Domain.Enums;

namespace Hafiz.Application.DTO.Sanad;

public class SanadChainDto
{
    public Guid Id { get; set; }
    public Guid InstituteId { get; set; }
    public Guid? TeacherId { get; set; }
    public string? TeacherName { get; set; }
    public Guid RiwayaId { get; set; }
    public string RiwayaName { get; set; } = string.Empty;
    public SanadTrackType TrackType { get; set; }
    public string TrackTypeName => TrackType.ToArabic();
    public RecitationMode RecitationMode { get; set; }
    public string RecitationModeName => RecitationMode.ToArabic();
    public IjazaKind? IjazaKind { get; set; }
    public string? IjazaKindName => IjazaKind?.ToArabic();
    public string Title { get; set; } = string.Empty;
    public bool IsVerified { get; set; }
    public Guid? VerifiedBy { get; set; }
    public string? VerifiedByName { get; set; }
    public DateTime? VerifiedAt { get; set; }
    public string? AttachmentUrl { get; set; }
    public List<SanadChainLinkDto> Links { get; set; } = new();
}
