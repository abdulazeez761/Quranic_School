using System;
using Hafiz.Application.DTO.StudentWird;
using Hafiz.DTOs.StudentPlan;

namespace Hafiz.Application.DTO.Sanad;

public class StudentSanadContextDto
{
    public bool Success { get; set; } = true;
    public string? Message { get; set; }
    public StudentSummaryDto? Student { get; set; }
    public StudentRoutinePlanDto? Plan { get; set; }
    public LastWirdsDto? LastWirds { get; set; }
    public TodayWirdsDto? TodayWirds { get; set; }
    public SanadTrackSummaryDto? Track { get; set; }
    public SanadSessionExtrasDto? TodayExtras { get; set; }

    public static StudentSanadContextDto Ok(
        StudentSummaryDto student,
        StudentRoutinePlanDto? plan,
        LastWirdsDto lastWirds,
        TodayWirdsDto todayWirds,
        SanadTrackSummaryDto? track,
        SanadSessionExtrasDto? todayExtras = null) =>
        new()
        {
            Success = true,
            Student = student,
            Plan = plan,
            LastWirds = lastWirds,
            TodayWirds = todayWirds,
            Track = track,
            TodayExtras = todayExtras
        };

    public static StudentSanadContextDto Fail(string message) =>
        new()
        {
            Success = false,
            Message = message
        };
}
