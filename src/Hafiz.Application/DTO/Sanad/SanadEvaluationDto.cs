using System;
using Hafiz.Domain.Enums;

namespace Hafiz.Application.DTO.Sanad;

public class SanadEvaluationDto
{
    public Guid Id { get; set; }
    public Guid TrackId { get; set; }
    public Guid ExaminerTeacherId { get; set; }
    public string ExaminerTeacherName { get; set; } = string.Empty;
    public SanadEvaluationType Type { get; set; }
    public string TypeName => Type.ToArabic();
    public DateTime Date { get; set; }
    public decimal Score { get; set; }
    public bool Passed { get; set; }
    public string? CoveredRange { get; set; }
    public string? Notes { get; set; }
}
