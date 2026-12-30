using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;

namespace Hafiz.Application.DTO.Settings
{
    public sealed record StudentInactivitySettingsSnapshot(
        bool AutoArchiveEnabled,
        int ThresholdDays,
        bool CountExcusedAsActive,
        bool RequireRecordedAbsence,
        DateTime? LastRunAtUtc
    );

    public sealed record AttendanceSettingsSnapshot(bool AutoMarkPresentOnWird);

    public sealed record InstituteSettingsSnapshot(
        Guid InstituteId,
        StudentInactivitySettingsSnapshot StudentInactivity,
        AttendanceSettingsSnapshot Attendance,
        DateTime UpdatedAtUtc
    );

    public class UpdateAttendanceSettingsDto
    {
        public bool AutoMarkPresentOnWird { get; set; } = true;
    }

    public class UpdateStudentInactivitySettingsDto
    {
        public bool AutoArchiveEnabled { get; set; }

        [Range(7, 365)]
        public int ThresholdDays { get; set; } = 30;

        public bool CountExcusedAsActive { get; set; } = true;
        public bool RequireRecordedAbsence { get; set; } = false;
    }

    public sealed record InactiveStudentPreviewDto(
        Guid StudentId,
        string FullName,
        List<string> ClassNames,
        DateTime? LastActiveDate,
        DateTime CreatedAt
    );

    public sealed record InactivityPreviewDiagnosticsDto(
        int ExcludedByRequireAbsenceCount,
        int ProtectedByExcusedCount,
        int NearestInactiveCount,
        DateTime? NearestLastActiveDate,
        int? NearestDaysSinceActive,
        int? NearestDaysRemaining
    );

    public sealed record InactivityPreviewResultDto(
        List<InactiveStudentPreviewDto> Students,
        InactivityPreviewDiagnosticsDto Diagnostics
    );
}
