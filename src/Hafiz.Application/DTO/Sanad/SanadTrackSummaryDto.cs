using System;
using Hafiz.Domain.Enums;
using Hafiz.Models;

namespace Hafiz.Application.DTO.Sanad;

public class SanadTrackSummaryDto
{
    public Guid Id { get; set; }
    public Guid StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public Guid ClassId { get; set; }
    public string ClassName { get; set; } = string.Empty;
    public Guid MujizTeacherId { get; set; }
    public string MujizTeacherName { get; set; } = string.Empty;
    public Guid RiwayaId { get; set; }
    public string RiwayaName { get; set; } = string.Empty;
    public string Qiraah { get; set; } = string.Empty;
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
    public decimal TotalPages { get; set; }
    public decimal CompletedPages { get; set; }
    public int ProgressPercent =>
        TotalPages > 0
            ? Math.Min(100, (int)Math.Round((double)CompletedPages / (double)TotalPages * 100))
            : 0;
    public int ProgressPercentage => ProgressPercent;
    public Surah? LastSurah { get; set; }
    public string? LastSurahName =>
        LastSurah.HasValue
            ? Hafiz.Common.Helper.Formatting.GetArabicSurahName(LastSurah.Value)
            : null;
    public int? LastAyah { get; set; }
    public SanadTrackStatus Status { get; set; }
    public string StatusName => Status.ToArabic();
    public DateTime StartedAt { get; set; }
    public DateTime? CompletedAt { get; set; }
    public bool HasPassedFinalExam { get; set; }
    public decimal? FinalExamScore { get; set; }
}
