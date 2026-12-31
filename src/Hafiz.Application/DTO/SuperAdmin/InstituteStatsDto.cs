using System;
using Hafiz.Common.Helper;

namespace Hafiz.Application.DTO.SuperAdmin
{
    public class InstituteSummaryStatsDto
    {
        public Guid InstituteId { get; set; }
        public int StudentsCount { get; set; }
        public int TeachersCount { get; set; }
        public int ParentsCount { get; set; }
        public int AdminsCount { get; set; }
        public int ClassesCount { get; set; }

        public int TotalWirds { get; set; }
        public int CompletedWirds { get; set; }
        public decimal TotalPagesAssigned { get; set; }
        public decimal TotalJuzAssigned { get; set; }

        public int MatnAssignmentsCount { get; set; }
        public int SanadTracksCount { get; set; }
        public int CertificatesCount { get; set; }
        public DateTime? LastActivityAt { get; set; }

        public double CompletionRate =>
            TotalWirds > 0 ? Math.Round((double)CompletedWirds * 100.0 / TotalWirds, 1) : 0.0;
    }

    public class WirdCategoryBreakdownDto
    {
        public int TotalCount { get; set; }
        public int CompletedCount { get; set; }
        public decimal TotalPages { get; set; }
        public decimal CompletedPages { get; set; }

        public decimal TotalJuz => Math.Round(TotalPages / WirdPageCalculator.PagesPerJuz, 1);
        public decimal CompletedJuz => Math.Round(CompletedPages / WirdPageCalculator.PagesPerJuz, 1);
        public double CompletionRate =>
            TotalCount > 0 ? Math.Round((double)CompletedCount * 100.0 / TotalCount, 1) : 0.0;
    }

    public class InstituteDetailedStatsDto
    {
        public Guid InstituteId { get; set; }

        // People & Structure
        public int TotalActiveUsersCount { get; set; }
        public int ArchivedUsersCount { get; set; }
        public int AdminsCount { get; set; }
        public int TeachersCount { get; set; }
        public int ActiveStudentsCount { get; set; }
        public int ArchivedStudentsCount { get; set; }
        public int MaleStudentsCount { get; set; }
        public int FemaleStudentsCount { get; set; }
        public int ParentsCount { get; set; }
        public int ClassesCount { get; set; }
        public int StudyProgramsCount { get; set; }
        public int MatnsCatalogCount { get; set; }

        // Quran Wirds
        public int TotalWirdsCount { get; set; }
        public int CompletedWirdsCount { get; set; }
        public int PendingWirdsCount { get; set; }
        public int UpcomingWirdsCount { get; set; }
        public decimal TotalPagesAssigned { get; set; }
        public decimal CompletedPages { get; set; }
        public decimal TotalJuzAssigned { get; set; }
        public decimal CompletedJuz { get; set; }
        public int Last30DaysWirdsCount { get; set; }
        public decimal Last30DaysPagesAssigned { get; set; }

        public double CompletionRate =>
            TotalWirdsCount > 0
                ? Math.Round((double)CompletedWirdsCount * 100.0 / TotalWirdsCount, 1)
                : 0.0;

        // Category Breakdowns
        public WirdCategoryBreakdownDto Memorization { get; set; } = new();
        public WirdCategoryBreakdownDto Revision { get; set; } = new();
        public WirdCategoryBreakdownDto Tajwid { get; set; } = new();
        public WirdCategoryBreakdownDto Other { get; set; } = new();

        // Matn, Sanad & Certificates
        public int MatnAssignmentsCount { get; set; }
        public int MatnCompletedCount { get; set; }
        public int ActiveSanadTracksCount { get; set; }
        public int CompletedSanadTracksCount { get; set; }
        public int SanadSessionsCount { get; set; }
        public int GrantedSanadsCount { get; set; }
        public int IssuedCertificatesCount { get; set; }

        // Attendance & Engagement
        public int StudentAttendanceTotal { get; set; }
        public int StudentAttendancePresentOrLate { get; set; }
        public double StudentAttendanceRate =>
            StudentAttendanceTotal > 0
                ? Math.Round((double)StudentAttendancePresentOrLate * 100.0 / StudentAttendanceTotal, 1)
                : 0.0;

        public int TeacherAttendanceTotal { get; set; }
        public double TeacherTotalWorkingHours { get; set; }
        public int ParentNotesCount { get; set; }
        public DateTime? LastActivityAt { get; set; }
    }
}
