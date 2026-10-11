using System;
using Hafiz.Domain.Enums;
using Hafiz.Models;

namespace Hafiz.Application.DTO.Sanad;

public class SanadSessionDto
{
    public Guid Id { get; set; }
    public Guid TrackId { get; set; }
    public Guid StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public Guid ClassId { get; set; }
    public string ClassName { get; set; } = string.Empty;
    public Guid TeacherId { get; set; }
    public string TeacherName { get; set; } = string.Empty;
    public DateTime AssignedDate { get; set; }
    public decimal? Amount { get; set; }
    public WirdUnit? AmountUnit { get; set; }
    public string AmountUnitName => AmountUnit switch
    {
        WirdUnit.Pages => "صفحة",
        WirdUnit.Ayahs => "آية",
        WirdUnit.Juz => "جزء",
        _ => "صفحة"
    };
    public decimal? EquivalentPages { get; set; }
    public Surah? FromSurah { get; set; }
    public string? FromSurahName => FromSurah.HasValue ? Hafiz.Common.Helper.Formatting.GetArabicSurahName(FromSurah.Value) : null;
    public string? FromAyah { get; set; }
    public Surah? ToSurah { get; set; }
    public string? ToSurahName => ToSurah.HasValue ? Hafiz.Common.Helper.Formatting.GetArabicSurahName(ToSurah.Value) : null;
    public int? ToAyah { get; set; }
    public AssignmentStatus Status { get; set; }
    public string StatusName => Status switch
    {
        AssignmentStatus.excellent => "ممتاز",
        AssignmentStatus.veryGood => "جيد جداً",
        AssignmentStatus.good => "جيد",
        AssignmentStatus.fair => "مقبول",
        AssignmentStatus.poor => "ضعيف",
        _ => "لم يحدد"
    };
    public string? Note { get; set; }
    public int MajorMistakes { get; set; }
    public int MinorMistakes { get; set; }
    public int Prompts { get; set; }
    public SanadSessionResult Result { get; set; }
    public string ResultName => Result.ToArabic();
    public string? ContinuityOverrideReason { get; set; }
}
