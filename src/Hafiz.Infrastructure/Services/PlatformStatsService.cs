using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Hafiz.Application.DTO.SuperAdmin;
using Hafiz.Application.Interfaces.Services;
using Hafiz.Common.Helper;
using Hafiz.Data;
using Hafiz.Domain.Enums;
using Hafiz.Models;
using Hafiz.Models.enums;
using Microsoft.EntityFrameworkCore;

namespace Hafiz.Infrastructure.Services
{
    public class PlatformStatsService : IPlatformStatsService
    {
        private readonly ApplicationDbContext _context;

        public PlatformStatsService(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task<PlatformStatsDto> GetPlatformStatsAsync()
        {
            var institutesCount = await _context.Institutes.CountAsync();
            var activeInstitutesCount = await _context.Institutes.CountAsync(i => i.IsActive);
            var studentsCount = await _context.Students.CountAsync();
            var teachersCount = await _context.Teachers.CountAsync();
            var parentsCount = await _context.Parents.CountAsync();
            var classesCount = await _context.Classes.CountAsync();

            var wirdRows = await _context
                .WirdAssignments.IgnoreQueryFilters()
                .AsNoTracking()
                .Select(w => new
                {
                    w.Status,
                    w.Amount,
                    w.AmountUnit,
                    w.EquivalentPages,
                    w.FromPage,
                    w.ToPage,
                    w.FromJuz,
                    w.ToJuz,
                })
                .ToListAsync();

            int totalWirds = wirdRows.Count;
            int completedWirds = 0;
            decimal totalPages = 0m;
            decimal completedPages = 0m;

            foreach (var w in wirdRows)
            {
                var pages = ComputeEquivalentPages(
                    w.Amount,
                    w.AmountUnit,
                    w.EquivalentPages,
                    w.FromPage,
                    w.ToPage,
                    w.FromJuz,
                    w.ToJuz
                );
                totalPages += pages;
                if (w.Status != AssignmentStatus.notSet)
                {
                    completedWirds++;
                    completedPages += pages;
                }
            }

            var matnAssignmentsCount = await _context.MatnAssignments.AsNoTracking().CountAsync();
            var sanadSessionsCount = await _context.SanadSessions.AsNoTracking().CountAsync();
            var certificatesCount = await _context
                .Certificates.AsNoTracking()
                .CountAsync(c => c.Status == CertificateStatus.Active);

            return new PlatformStatsDto
            {
                InstitutesCount = institutesCount,
                ActiveInstitutesCount = activeInstitutesCount,
                StudentsCount = studentsCount,
                TeachersCount = teachersCount,
                ParentsCount = parentsCount,
                ClassesCount = classesCount,
                TotalWirdsCount = totalWirds,
                CompletedWirdsCount = completedWirds,
                TotalPagesAssigned = Math.Round(totalPages, 1),
                TotalJuzAssigned = Math.Round(totalPages / WirdPageCalculator.PagesPerJuz, 1),
                CompletedPages = Math.Round(completedPages, 1),
                CompletedJuz = Math.Round(completedPages / WirdPageCalculator.PagesPerJuz, 1),
                MatnAssignmentsCount = matnAssignmentsCount,
                SanadSessionsCount = sanadSessionsCount,
                CertificatesIssuedCount = certificatesCount,
            };
        }

        public async Task<Dictionary<Guid, InstituteSummaryStatsDto>> GetAllInstituteSummariesAsync()
        {
            var result = new Dictionary<Guid, InstituteSummaryStatsDto>();

            InstituteSummaryStatsDto GetOrCreate(Guid instituteId)
            {
                if (!result.TryGetValue(instituteId, out var dto))
                {
                    dto = new InstituteSummaryStatsDto { InstituteId = instituteId };
                    result[instituteId] = dto;
                }
                return dto;
            }

            // 1. Active users by institute & role
            var userCounts = await _context
                .Users.AsNoTracking()
                .Where(u => u.InstituteId.HasValue)
                .GroupBy(u => new { InstituteId = u.InstituteId!.Value, u.Role })
                .Select(g => new
                {
                    g.Key.InstituteId,
                    g.Key.Role,
                    Count = g.Count(),
                })
                .ToListAsync();

            foreach (var row in userCounts)
            {
                var dto = GetOrCreate(row.InstituteId);
                switch (row.Role)
                {
                    case UserRole.Student:
                        dto.StudentsCount = row.Count;
                        break;
                    case UserRole.Teacher:
                        dto.TeachersCount = row.Count;
                        break;
                    case UserRole.Parent:
                        dto.ParentsCount = row.Count;
                        break;
                    case UserRole.Admin:
                        dto.AdminsCount = row.Count;
                        break;
                }
            }

            // 2. Classes per institute
            var classCounts = await _context
                .Classes.AsNoTracking()
                .Where(c => c.InstituteId.HasValue)
                .GroupBy(c => c.InstituteId!.Value)
                .Select(g => new { InstituteId = g.Key, Count = g.Count() })
                .ToListAsync();

            foreach (var row in classCounts)
            {
                GetOrCreate(row.InstituteId).ClassesCount = row.Count;
            }

            // 3. Wirds per institute (including historical records of archived students)
            var wirdRows = await _context
                .WirdAssignments.IgnoreQueryFilters()
                .AsNoTracking()
                .Where(w => w.Student.StudentInfo.InstituteId.HasValue)
                .Select(w => new
                {
                    InstituteId = w.Student.StudentInfo.InstituteId!.Value,
                    w.Status,
                    w.Amount,
                    w.AmountUnit,
                    w.EquivalentPages,
                    w.FromPage,
                    w.ToPage,
                    w.FromJuz,
                    w.ToJuz,
                    w.AssignedDate,
                })
                .ToListAsync();

            foreach (var group in wirdRows.GroupBy(w => w.InstituteId))
            {
                var dto = GetOrCreate(group.Key);
                decimal totalPages = 0m;
                int completed = 0;
                DateTime? latestDate = null;

                foreach (var w in group)
                {
                    totalPages += ComputeEquivalentPages(
                        w.Amount,
                        w.AmountUnit,
                        w.EquivalentPages,
                        w.FromPage,
                        w.ToPage,
                        w.FromJuz,
                        w.ToJuz
                    );
                    if (w.Status != AssignmentStatus.notSet)
                        completed++;
                    if (!latestDate.HasValue || w.AssignedDate > latestDate.Value)
                        latestDate = w.AssignedDate;
                }

                dto.TotalWirds = group.Count();
                dto.CompletedWirds = completed;
                dto.TotalPagesAssigned = Math.Round(totalPages, 1);
                dto.TotalJuzAssigned = Math.Round(totalPages / WirdPageCalculator.PagesPerJuz, 1);
                if (latestDate.HasValue && (!dto.LastActivityAt.HasValue || latestDate.Value > dto.LastActivityAt.Value))
                    dto.LastActivityAt = latestDate.Value;
            }

            // 4. Matn assignments per institute
            var matnCounts = await _context
                .MatnAssignments.AsNoTracking()
                .Where(m => m.Student.StudentInfo.InstituteId.HasValue)
                .GroupBy(m => m.Student.StudentInfo.InstituteId!.Value)
                .Select(g => new
                {
                    InstituteId = g.Key,
                    Count = g.Count(),
                    Latest = g.Max(x => x.AssignedDate),
                })
                .ToListAsync();

            foreach (var row in matnCounts)
            {
                var dto = GetOrCreate(row.InstituteId);
                dto.MatnAssignmentsCount = row.Count;
                if (!dto.LastActivityAt.HasValue || row.Latest > dto.LastActivityAt.Value)
                    dto.LastActivityAt = row.Latest;
            }

            // 5. Sanad tracks per institute
            var sanadCounts = await _context
                .StudentSanadTracks.AsNoTracking()
                .GroupBy(t => t.InstituteId)
                .Select(g => new { InstituteId = g.Key, Count = g.Count() })
                .ToListAsync();

            foreach (var row in sanadCounts)
            {
                GetOrCreate(row.InstituteId).SanadTracksCount = row.Count;
            }

            // 6. Active certificates per institute
            var certCounts = await _context
                .Certificates.AsNoTracking()
                .Where(c => c.Status == CertificateStatus.Active)
                .GroupBy(c => c.InstituteId)
                .Select(g => new { InstituteId = g.Key, Count = g.Count() })
                .ToListAsync();

            foreach (var row in certCounts)
            {
                GetOrCreate(row.InstituteId).CertificatesCount = row.Count;
            }

            return result;
        }

        public async Task<InstituteDetailedStatsDto> GetInstituteDetailedStatsAsync(Guid instituteId)
        {
            var stats = new InstituteDetailedStatsDto { InstituteId = instituteId };

            // 1. Users (active + archived)
            var users = await _context
                .Users.IgnoreQueryFilters()
                .AsNoTracking()
                .Where(u => u.InstituteId == instituteId)
                .Select(u => new { u.Role, u.IsDeleted })
                .ToListAsync();

            stats.TotalActiveUsersCount = users.Count(u => !u.IsDeleted);
            stats.ArchivedUsersCount = users.Count(u => u.IsDeleted);
            stats.AdminsCount = users.Count(u => !u.IsDeleted && u.Role == UserRole.Admin);
            stats.TeachersCount = users.Count(u => !u.IsDeleted && u.Role == UserRole.Teacher);
            stats.ParentsCount = users.Count(u => !u.IsDeleted && u.Role == UserRole.Parent);

            // 2. Students breakdown (active, archived, gender)
            var students = await _context
                .Students.IgnoreQueryFilters()
                .AsNoTracking()
                .Where(s => s.StudentInfo.InstituteId == instituteId)
                .Select(s => new
                {
                    IsDeleted = s.IsDeleted || s.StudentInfo.IsDeleted,
                    s.sex,
                })
                .ToListAsync();

            stats.ActiveStudentsCount = students.Count(s => !s.IsDeleted);
            stats.ArchivedStudentsCount = students.Count(s => s.IsDeleted);
            stats.MaleStudentsCount = students.Count(s => !s.IsDeleted && s.sex == Sex.male);
            stats.FemaleStudentsCount = students.Count(s => !s.IsDeleted && s.sex == Sex.female);

            // 3. Classes, Programs, Matns
            stats.ClassesCount = await _context.Classes.AsNoTracking().CountAsync(c => c.InstituteId == instituteId);
            stats.StudyProgramsCount = await _context.StudyPrograms.AsNoTracking().CountAsync(p => p.InstituteId == instituteId);
            stats.MatnsCatalogCount = await _context.Matns.AsNoTracking().CountAsync(m => m.InstituteId == instituteId);

            // 4. Quran Wirds + Breakdown by Type + Last 30 days
            var cutoff30Days = DateTime.UtcNow.AddDays(-30);
            var wirds = await _context
                .WirdAssignments.IgnoreQueryFilters()
                .AsNoTracking()
                .Where(w => w.Student.StudentInfo.InstituteId == instituteId)
                .Select(w => new
                {
                    w.Type,
                    w.Status,
                    w.IsUpcoming,
                    w.Amount,
                    w.AmountUnit,
                    w.EquivalentPages,
                    w.FromPage,
                    w.ToPage,
                    w.FromJuz,
                    w.ToJuz,
                    w.AssignedDate,
                })
                .ToListAsync();

            decimal totalPages = 0m;
            decimal completedPages = 0m;
            decimal last30Pages = 0m;
            int last30Count = 0;
            DateTime? latestActivity = null;

            foreach (var w in wirds)
            {
                var pages = ComputeEquivalentPages(
                    w.Amount,
                    w.AmountUnit,
                    w.EquivalentPages,
                    w.FromPage,
                    w.ToPage,
                    w.FromJuz,
                    w.ToJuz
                );
                var isCompleted = w.Status != AssignmentStatus.notSet;

                totalPages += pages;
                if (isCompleted)
                {
                    stats.CompletedWirdsCount++;
                    completedPages += pages;
                }
                else
                {
                    stats.PendingWirdsCount++;
                }

                if (w.IsUpcoming)
                    stats.UpcomingWirdsCount++;

                if (w.AssignedDate >= cutoff30Days)
                {
                    last30Count++;
                    last30Pages += pages;
                }

                if (!latestActivity.HasValue || w.AssignedDate > latestActivity.Value)
                    latestActivity = w.AssignedDate;

                var bucket = w.Type switch
                {
                    AssignmentType.Memorization => stats.Memorization,
                    AssignmentType.Revision => stats.Revision,
                    AssignmentType.Tajwid => stats.Tajwid,
                    _ => stats.Other,
                };
                bucket.TotalCount++;
                bucket.TotalPages += pages;
                if (isCompleted)
                {
                    bucket.CompletedCount++;
                    bucket.CompletedPages += pages;
                }
            }

            stats.TotalWirdsCount = wirds.Count;
            stats.TotalPagesAssigned = Math.Round(totalPages, 1);
            stats.CompletedPages = Math.Round(completedPages, 1);
            stats.TotalJuzAssigned = Math.Round(totalPages / WirdPageCalculator.PagesPerJuz, 1);
            stats.CompletedJuz = Math.Round(completedPages / WirdPageCalculator.PagesPerJuz, 1);
            stats.Last30DaysWirdsCount = last30Count;
            stats.Last30DaysPagesAssigned = Math.Round(last30Pages, 1);

            stats.Memorization.TotalPages = Math.Round(stats.Memorization.TotalPages, 1);
            stats.Memorization.CompletedPages = Math.Round(stats.Memorization.CompletedPages, 1);
            stats.Revision.TotalPages = Math.Round(stats.Revision.TotalPages, 1);
            stats.Revision.CompletedPages = Math.Round(stats.Revision.CompletedPages, 1);
            stats.Tajwid.TotalPages = Math.Round(stats.Tajwid.TotalPages, 1);
            stats.Tajwid.CompletedPages = Math.Round(stats.Tajwid.CompletedPages, 1);
            stats.Other.TotalPages = Math.Round(stats.Other.TotalPages, 1);
            stats.Other.CompletedPages = Math.Round(stats.Other.CompletedPages, 1);

            // 5. Matn Assignments
            var matnList = await _context
                .MatnAssignments.AsNoTracking()
                .Where(m => m.Student.StudentInfo.InstituteId == instituteId)
                .Select(m => new { m.IsCompleted, m.Status, m.AssignedDate })
                .ToListAsync();

            stats.MatnAssignmentsCount = matnList.Count;
            stats.MatnCompletedCount = matnList.Count(m => m.IsCompleted || m.Status != AssignmentStatus.notSet);
            var latestMatn = matnList.Count > 0 ? matnList.Max(m => m.AssignedDate) : (DateTime?)null;
            if (latestMatn.HasValue && (!latestActivity.HasValue || latestMatn.Value > latestActivity.Value))
                latestActivity = latestMatn.Value;

            // 6. Sanad & Ijazah
            var sanadTracks = await _context
                .StudentSanadTracks.AsNoTracking()
                .Where(t => t.InstituteId == instituteId)
                .Select(t => t.Status)
                .ToListAsync();

            stats.ActiveSanadTracksCount = sanadTracks.Count(s =>
                s == SanadTrackStatus.Active
                || s == SanadTrackStatus.Paused
                || s == SanadTrackStatus.ReadyForFinalExam
            );
            stats.CompletedSanadTracksCount = sanadTracks.Count(s => s == SanadTrackStatus.Completed);

            stats.SanadSessionsCount = await _context
                .SanadSessions.AsNoTracking()
                .CountAsync(s => s.Track != null && s.Track.InstituteId == instituteId);

            stats.GrantedSanadsCount = await _context
                .StudentSanads.AsNoTracking()
                .CountAsync(s => s.InstituteId == instituteId && s.Status == StudentSanadStatus.Active);

            stats.IssuedCertificatesCount = await _context
                .Certificates.AsNoTracking()
                .CountAsync(c => c.InstituteId == instituteId && c.Status == CertificateStatus.Active);

            // 7. Attendance & Parent Notes
            var studentAttendances = await _context
                .StudentAttendances.AsNoTracking()
                .Where(a => a.Class.InstituteId == instituteId)
                .Select(a => new { a.Status, a.Date })
                .ToListAsync();

            stats.StudentAttendanceTotal = studentAttendances.Count;
            stats.StudentAttendancePresentOrLate = studentAttendances.Count(a =>
                a.Status == AttendanceStatus.Present || a.Status == AttendanceStatus.Late
            );
            var latestAtt = studentAttendances.Count > 0 ? studentAttendances.Max(a => a.Date) : (DateTime?)null;
            if (latestAtt.HasValue && (!latestActivity.HasValue || latestAtt.Value > latestActivity.Value))
                latestActivity = latestAtt.Value;

            var teacherAttendances = await _context
                .teacherAttendances.AsNoTracking()
                .Where(a => a.Class.InstituteId == instituteId)
                .Select(a => a.WorkingHours)
                .ToListAsync();

            stats.TeacherAttendanceTotal = teacherAttendances.Count;
            stats.TeacherTotalWorkingHours = Math.Round(teacherAttendances.Sum(h => (double)h), 1);

            stats.ParentNotesCount = await _context
                .ParentNotes.AsNoTracking()
                .CountAsync(n => n.Student.StudentInfo.InstituteId == instituteId);

            stats.LastActivityAt = latestActivity;

            return stats;
        }

        private static decimal ComputeEquivalentPages(
            decimal? amount,
            WirdUnit? amountUnit,
            decimal? equivalentPages,
            int? fromPage,
            int? toPage,
            int? fromJuz,
            int? toJuz
        )
        {
            if (amount.HasValue && amountUnit.HasValue)
            {
                return amountUnit.Value switch
                {
                    WirdUnit.Pages => amount.Value,
                    WirdUnit.Juz => amount.Value * WirdPageCalculator.PagesPerJuz,
                    WirdUnit.Ayahs => equivalentPages ?? 0m,
                    _ => 0m,
                };
            }

            if (fromPage.HasValue && toPage.HasValue && toPage.Value >= fromPage.Value)
            {
                return toPage.Value - fromPage.Value + 1;
            }

            if (fromJuz.HasValue && toJuz.HasValue && toJuz.Value >= fromJuz.Value)
            {
                return (toJuz.Value - fromJuz.Value + 1) * WirdPageCalculator.PagesPerJuz;
            }

            return 0m;
        }
    }
}
