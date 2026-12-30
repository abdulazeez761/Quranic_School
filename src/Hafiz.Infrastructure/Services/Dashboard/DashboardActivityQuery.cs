using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Hafiz.Data;
using Hafiz.DTOs.Dashboard;
using Hafiz.Models;
using Microsoft.EntityFrameworkCore;

namespace Hafiz.Infrastructure.Services.Dashboard
{
    /// <summary>
    /// يجلب أنشطة اليوم في مراكز التحفيظ (أوراد جديدة، تسجيل حضور طلاب/معلمين)
    /// لعرضها ضمن قسمَين منفصلَين على لوحة الإدارة، مع دعم التحميل التدريجي (Load more).
    /// حضور الطلاب مُجمَّع على مستوى الحلقة+التاريخ حتى لا تُغرق القائمة بسجل لكل طالب.
    /// </summary>
    internal sealed class DashboardActivityQuery
    {
        // حد أمان لكل مصدر لمنع سحب أعداد ضخمة عند الأيام النادرة النشاط العالي جدًا.
        private const int PerSourceCap = 500;

        private readonly ApplicationDbContext _context;

        public DashboardActivityQuery(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<DashboardActivityPage> GetTodaysPageAsync(
            Guid? instituteId,
            DashboardActivityCategory category,
            int page,
            int pageSize
        )
        {
            page = Math.Max(0, page);
            pageSize = Math.Clamp(pageSize, 1, 50);
            var (from, toExclusive) = TodayRange();

            var all = category switch
            {
                DashboardActivityCategory.QuranWirds => await FetchQuranWirdsAsync(instituteId, from, toExclusive),
                DashboardActivityCategory.Matns => await FetchMatnWirdsAsync(instituteId, from, toExclusive),
                DashboardActivityCategory.Sanad => await FetchSanadWirdsAsync(instituteId, from, toExclusive),
                DashboardActivityCategory.Attendance => await FetchAttendanceAsync(instituteId, from, toExclusive),
                _ => await FetchQuranWirdsAsync(instituteId, from, toExclusive),
            };

            all = all.OrderByDescending(a => a.Timestamp.ToUniversalTime()).ToList();
            var slice = all.Skip(page * pageSize).Take(pageSize).ToList();

            return new DashboardActivityPage
            {
                Category = category,
                Items = slice,
                HasMore = all.Count > (page + 1) * pageSize,
                NextPage = page + 1,
                TotalToday = all.Count,
            };
        }

        private sealed class RawWirdRow
        {
            public AssignmentType Type { get; set; }
            public decimal? Amount { get; set; }
            public WirdUnit? AmountUnit { get; set; }
            public DateTime AssignedDate { get; set; }
            public string First { get; set; } = string.Empty;
            public string Second { get; set; } = string.Empty;
            public string? ClassName { get; set; }
            public Hafiz.Domain.Enums.ProgramType? ProgramType { get; set; }
            public string? ProgramName { get; set; }
            public Hafiz.Domain.Enums.ProgramType? FallbackProgramType { get; set; }
            public string? FallbackProgramName { get; set; }
        }

        private async Task<List<RawWirdRow>> FetchRawWirdRowsAsync(
            Guid? instituteId,
            DateTime from,
            DateTime toExclusive
        )
        {
            var query = instituteId.HasValue
                ? _context.WirdAssignments.Where(w =>
                    w.Student.StudentInfo.InstituteId == instituteId
                )
                : _context.WirdAssignments.AsQueryable();

            return await query
                .Where(w => w.AssignedDate >= from && w.AssignedDate < toExclusive)
                .OrderByDescending(w => w.AssignedDate)
                .Take(PerSourceCap)
                .Select(w => new RawWirdRow
                {
                    Type = w.Type,
                    Amount = w.Amount,
                    AmountUnit = w.AmountUnit,
                    AssignedDate = w.AssignedDate,
                    First = w.Student.StudentInfo.FirstName,
                    Second = w.Student.StudentInfo.SecondName,
                    ClassName = w.Class != null
                        ? w.Class.Name
                        : w.Student.Classes.OrderBy(c => c.Name).Select(c => c.Name).FirstOrDefault(),
                    ProgramType = w.Class != null && w.Class.StudyProgram != null
                        ? (Hafiz.Domain.Enums.ProgramType?)w.Class.StudyProgram.Type
                        : null,
                    ProgramName = w.Class != null && w.Class.StudyProgram != null
                        ? w.Class.StudyProgram.Name
                        : null,
                    FallbackProgramType = w.Class == null
                        ? w.Student.Classes.Where(c => c.StudyProgram != null).Select(c => (Hafiz.Domain.Enums.ProgramType?)c.StudyProgram!.Type).FirstOrDefault()
                        : null,
                    FallbackProgramName = w.Class == null
                        ? w.Student.Classes.Where(c => c.StudyProgram != null).Select(c => c.StudyProgram!.Name).FirstOrDefault()
                        : null,
                })
                .ToListAsync();
        }

        private async Task<List<DashboardActivityItem>> FetchQuranWirdsAsync(
            Guid? instituteId,
            DateTime from,
            DateTime toExclusive
        )
        {
            var rows = await FetchRawWirdRowsAsync(instituteId, from, toExclusive);

            return rows.Select(r => new DashboardActivityItem
            {
                Kind = r.Type switch
                {
                    AssignmentType.Memorization => DashboardActivityKind.WirdMemorization,
                    AssignmentType.Revision => DashboardActivityKind.WirdRevision,
                    AssignmentType.Tajwid => DashboardActivityKind.WirdTajwid,
                    _ => DashboardActivityKind.WirdRevision,
                },
                Title = r.Type switch
                {
                    AssignmentType.Memorization => "ورد حفظ جديد",
                    AssignmentType.Revision => "ورد مراجعة جديد",
                    AssignmentType.Tajwid => "ورد تجويد جديد",
                    _ => "ورد قرآن جديد",
                },
                Subtitle = DashboardActivityFormatter.BuildWirdSubtitle(
                    r.First,
                    r.Second,
                    r.ClassName,
                    r.Amount,
                    r.AmountUnit
                ),
                // WirdAssignments.AssignedDate يُخزّن بالتوقيت المحلي (GetUserNow / DateTime.Now)
                Timestamp = DateTime.SpecifyKind(r.AssignedDate, DateTimeKind.Local),
            }).ToList();
        }

        private async Task<List<DashboardActivityItem>> FetchSanadWirdsAsync(
            Guid? instituteId,
            DateTime from,
            DateTime toExclusive
        )
        {
            var query = instituteId.HasValue
                ? _context.SanadSessions.Where(s => s.Student.StudentInfo.InstituteId == instituteId)
                : _context.SanadSessions.AsQueryable();

            var sessions = await query
                .Where(s => s.AssignedDate >= from && s.AssignedDate < toExclusive)
                .OrderByDescending(s => s.AssignedDate)
                .Take(PerSourceCap)
                .Select(s => new
                {
                    s.AssignedDate,
                    s.CreatedAt,
                    s.Amount,
                    s.AmountUnit,
                    First = s.Student.StudentInfo.FirstName,
                    Second = s.Student.StudentInfo.SecondName,
                    ClassName = s.Class != null ? s.Class.Name : string.Empty,
                    TrackType = s.Track != null ? s.Track.TrackType : Hafiz.Domain.Enums.SanadTrackType.Sanad,
                    RiwayaName = s.Track != null && s.Track.Riwaya != null ? s.Track.Riwaya.DisplayName : string.Empty
                })
                .ToListAsync();

            return sessions.Select(s => new DashboardActivityItem
            {
                Kind = DashboardActivityKind.SanadMemorization,
                Title = s.TrackType == Hafiz.Domain.Enums.SanadTrackType.Ijaza
                    ? "جلسة إجازة قرآنية"
                    : "جلسة عرض وسند",
                Subtitle = DashboardActivityFormatter.BuildWirdSubtitle(
                    s.First,
                    s.Second,
                    string.IsNullOrEmpty(s.ClassName) ? s.RiwayaName : $"{s.ClassName} - {s.RiwayaName}",
                    s.Amount,
                    s.AmountUnit
                ),
                Timestamp = s.AssignedDate.TimeOfDay == TimeSpan.Zero
                    ? DateTime.SpecifyKind(s.CreatedAt, DateTimeKind.Utc)
                    : DateTime.SpecifyKind(s.AssignedDate, DateTimeKind.Local),
            }).ToList();
        }

        private async Task<List<DashboardActivityItem>> FetchMatnWirdsAsync(
            Guid? instituteId,
            DateTime from,
            DateTime toExclusive
        )
        {
            var matnQuery = instituteId.HasValue
                ? _context.MatnAssignments.Where(m =>
                    m.Student.StudentInfo.InstituteId == instituteId
                )
                : _context.MatnAssignments.AsQueryable();

            var matnRows = await matnQuery
                .Where(m => m.AssignedDate >= from && m.AssignedDate < toExclusive)
                .OrderByDescending(m => m.AssignedDate)
                .Take(PerSourceCap)
                .Select(m => new
                {
                    m.PerformanceType,
                    m.Amount,
                    m.Unit,
                    m.ChapterName,
                    m.FromNumber,
                    m.ToNumber,
                    m.AssignedDate,
                    First = m.Student.StudentInfo.FirstName,
                    Second = m.Student.StudentInfo.SecondName,
                    ClassName = m.Class != null ? m.Class.Name : "",
                })
                .ToListAsync();

            return matnRows.Select(m =>
            {
                var kind = m.PerformanceType switch
                {
                    Hafiz.Domain.Enums.MatnPerformanceType.Memorization => DashboardActivityKind.MatnMemorization,
                    Hafiz.Domain.Enums.MatnPerformanceType.Revision => DashboardActivityKind.MatnRevision,
                    Hafiz.Domain.Enums.MatnPerformanceType.Mudarasah => DashboardActivityKind.MatnMudarasah,
                    _ => DashboardActivityKind.MatnMemorization,
                };
                var title = m.PerformanceType switch
                {
                    Hafiz.Domain.Enums.MatnPerformanceType.Memorization => "ورد حفظ متن",
                    Hafiz.Domain.Enums.MatnPerformanceType.Revision => "ورد مراجعة متن",
                    Hafiz.Domain.Enums.MatnPerformanceType.Mudarasah => "ورد مدارسة متن",
                    _ => "ورد متن",
                };

                string unitName = m.Unit switch
                {
                    Hafiz.Domain.Enums.MatnUnit.Verses => "أبيات",
                    Hafiz.Domain.Enums.MatnUnit.Lines => "سطور",
                    Hafiz.Domain.Enums.MatnUnit.Pages => "صفحات",
                    Hafiz.Domain.Enums.MatnUnit.Chapters => "أبواب",
                    Hafiz.Domain.Enums.MatnUnit.Hadiths => "أحاديث",
                    _ => "وحدات",
                };

                var details = m.Amount.HasValue ? $"{m.Amount.Value:0.##} {unitName}" : "";
                if (m.FromNumber.HasValue && m.ToNumber.HasValue)
                {
                    details = $"{details} (من {m.FromNumber} إلى {m.ToNumber})".Trim();
                }
                if (!string.IsNullOrWhiteSpace(m.ChapterName))
                {
                    details = string.IsNullOrEmpty(details) ? m.ChapterName : $"{m.ChapterName} · {details}";
                }

                var studentName = $"{m.First} {m.Second}".Trim();
                var formattedClass = DashboardActivityFormatter.FormatClassName(m.ClassName);
                var classPart = string.IsNullOrEmpty(formattedClass) ? "" : $" · {formattedClass}";
                var subtitle = $"{studentName}{classPart} · {details}".Trim(' ', '·');

                return new DashboardActivityItem
                {
                    Kind = kind,
                    Title = title,
                    Subtitle = subtitle,
                    // MatnAssignmentService يخزّن AssignedDate بـ DateTime.UtcNow (أو تاريخ منتصف الليل بدون وقت عند اختيار تاريخ فقط)
                    Timestamp = m.AssignedDate.TimeOfDay == TimeSpan.Zero
                        ? DateTime.SpecifyKind(m.AssignedDate, DateTimeKind.Local)
                        : DateTime.SpecifyKind(m.AssignedDate, DateTimeKind.Utc),
                };
            }).ToList();
        }

        private async Task<List<DashboardActivityItem>> FetchAttendanceAsync(
            Guid? instituteId,
            DateTime from,
            DateTime toExclusive
        )
        {
            var students = await FetchStudentAttendanceAsync(instituteId, from, toExclusive);
            var teachers = await FetchTeacherAttendanceAsync(instituteId, from, toExclusive);
            return students.Concat(teachers).ToList();
        }

        private async Task<IEnumerable<DashboardActivityItem>> FetchStudentAttendanceAsync(
            Guid? instituteId,
            DateTime from,
            DateTime toExclusive
        )
        {
            IQueryable<StudentAttendance>? query = instituteId.HasValue
                ? _context.StudentAttendances.Where(a =>
                    a.Student.StudentInfo.InstituteId == instituteId
                )
                : _context.StudentAttendances.AsQueryable();

            var rows = await query
                .Where(a => a.Date >= from && a.Date < toExclusive)
                .GroupBy(a => new
                {
                    a.ClassId,
                    a.Class.Name,
                    a.Date,
                })
                .OrderByDescending(g => g.Key.Date)
                .Take(PerSourceCap)
                .Select(g => new
                {
                    total = g.FirstOrDefault()!.Class.Students.Count(),
                    g.Key.Name,
                    g.Key.Date,
                    Present = g.Count(a => a.Status == AttendanceStatus.Present),
                    Absent = g.Count(a => a.Status == AttendanceStatus.Absent),
                    Excused = g.Count(a => a.Status == AttendanceStatus.Excused),
                    Late = g.Count(a => a.Status == AttendanceStatus.Late),
                })
                .ToListAsync();

            return rows.Select(r => new DashboardActivityItem
            {
                Kind = DashboardActivityKind.StudentAttendance,
                Title = "تسجيل حضور طلاب",
                Subtitle = DashboardActivityFormatter.FormatClassName(r.Name),
                Counts = new AttendanceCountsSummary
                {
                    Present = r.Present,
                    Absent = r.Absent,
                    Excused = r.Excused,
                    Late = r.Late,
                    Total = r.total,
                },
                // StudentAttendances.Date تاريخ فقط بالتوقيت المحلي (00:00:00)
                Timestamp = DateTime.SpecifyKind(r.Date, DateTimeKind.Local),
            });
        }

        private async Task<IEnumerable<DashboardActivityItem>> FetchTeacherAttendanceAsync(
            Guid? instituteId,
            DateTime from,
            DateTime toExclusive
        )
        {
            var query = instituteId.HasValue
                ? _context.teacherAttendances.Where(a =>
                    a.Teacher.TeacherInfo.InstituteId == instituteId
                )
                : _context.teacherAttendances.AsQueryable();

            var rows = await query
                .Where(a => a.Date >= from && a.Date < toExclusive)
                .OrderByDescending(a => a.Date)
                .Take(PerSourceCap)
                .Select(a => new
                {
                    First = a.Teacher.TeacherInfo.FirstName,
                    Second = a.Teacher.TeacherInfo.SecondName,
                    ClassName = a.Class.Name,
                    a.Date,
                    a.Status,
                })
                .ToListAsync();

            return rows.Select(r => new DashboardActivityItem
            {
                Kind = DashboardActivityKind.TeacherAttendance,
                Title = "حضور معلم",
                Subtitle = DashboardActivityFormatter.BuildTeacherAttendanceSubtitle(
                    r.First,
                    r.Second,
                    r.ClassName
                ),
                TeacherStatus = r.Status,
                Timestamp = DateTime.SpecifyKind(r.Date, DateTimeKind.Local),
            });
        }

        private static (DateTime from, DateTime toExclusive) TodayRange()
        {
            var today = DateTime.Today;
            return (today, today.AddDays(1));
        }
    }
}
