using System;
using Hafiz.Domain.Enums;

namespace Hafiz.Application.DTO.Sanad;

public class StudentSanadDto
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public StudentSanadSource Source { get; set; }
    public string SourceName => Source.ToArabic();
    public Guid? TrackId { get; set; }
    public Guid RiwayaId { get; set; }
    public string RiwayaName { get; set; } = string.Empty;
    public SanadTrackType TrackType { get; set; }
    public string TrackTypeName => TrackType.ToArabic();
    public RecitationMode RecitationMode { get; set; }
    public string RecitationModeName => RecitationMode.ToArabic();
    public IjazaKind? IjazaKind { get; set; }
    public string? IjazaKindName => IjazaKind?.ToArabic();
    public SanadScope Scope { get; set; }
    public string ScopeName => Scope.ToArabic();
    public int? FromJuz { get; set; }
    public int? ToJuz { get; set; }
    public Guid? MujizTeacherId { get; set; }
    public string? MujizTeacherName { get; set; }
    public string? ExternalMujizName { get; set; }
    public string DisplayMujizName => MujizTeacherName ?? ExternalMujizName ?? "غير محدد";
    public Guid? SanadChainId { get; set; }
    public string? ChainSnapshotJson { get; set; }
    public DateTime GrantedAt { get; set; }
    public string? GrantedAtHijri { get; set; }
    public string? GrantPlace { get; set; }
    public decimal? FinalScore { get; set; }
    public Guid? CertificateId { get; set; }
    public string? CertificateNumber { get; set; }
    public StudentSanadStatus Status { get; set; }
    public string StatusName => Status.ToArabic();
    public string? AttachmentUrl { get; set; }
}
