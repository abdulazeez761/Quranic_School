using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Settings;
using Hafiz.Data;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;
using Hafiz.DTOs;
using Hafiz.Models;
using Hafiz.Models.enums;
using Hafiz.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Hafiz.Repositories
{
    public class StudentRepository : IStudentRepository
    {
        private readonly ApplicationDbContext _context;

        public StudentRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task AddAsync(User user, Student ReceivedStudent)
        {
            ReceivedStudent.StudentInfo = user;
            await _context.Students.AddAsync(ReceivedStudent);
            await _context.SaveChangesAsync();
        }

        public async Task<bool> DeleteAsync(Guid id, Guid? instituteId = null)
        {
            var query = _context.Students.Include(s => s.StudentInfo).AsQueryable();

            if (instituteId.HasValue)
            {
                query = query.Where(s => s.StudentInfo.InstituteId == instituteId.Value);
            }

            var student = await query.FirstOrDefaultAsync(s => s.UserId == id);

            if (student is null)
                return false;

            _context.Students.Remove(student);
            if (student.StudentInfo != null)
            {
                _context.Users.Remove(student.StudentInfo);
            }

            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<Student>> GetAllAsync()
        {
            return await _context
                .Students.Include(t => t.StudentInfo)
                .Include(s => s.Classes)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<Student?> GetByEmailAsync(string email)
        {
            return await _context
                .Students.Include(t => t.StudentInfo)
                .FirstOrDefaultAsync(t => t.StudentInfo.Email == email);
        }

        public async Task<Student?> GetByIdAsync(Guid id, Guid? instituteId = null)
        {
            var query = _context
                .Students.Include(t => t.StudentInfo)
                .Include(s => s.wirds)
                .Include(s => s.Classes)
                .ThenInclude(c => c.Teachers)
                .Include(s => s.Attendances)
                .ThenInclude(a => a.Class)
                .AsQueryable();

            if (instituteId.HasValue)
            {
                query = query.Where(s => s.StudentInfo.InstituteId == instituteId.Value);
            }

            return await query.AsSplitQuery().FirstOrDefaultAsync(t => t.UserId == id);
        }

        public async Task<Student?> GetStudentBasicByIdAsync(Guid id, Guid? instituteId = null)
        {
            var query = _context.Students.Include(s => s.StudentInfo).AsNoTracking().AsQueryable();

            if (instituteId.HasValue)
            {
                query = query.Where(s => s.StudentInfo.InstituteId == instituteId.Value);
            }

            return await query.FirstOrDefaultAsync(s => s.UserId == id);
        }

        public async Task<Student?> GetStudentWithClassesAsync(Guid id, Guid? instituteId = null)
        {
            var query = _context
                .Students.Include(t => t.StudentInfo)
                .Include(s => s.Classes)
                .ThenInclude(c => c.Teachers)
                .AsNoTracking()
                .AsSplitQuery()
                .AsQueryable();

            if (instituteId.HasValue)
            {
                query = query.Where(s => s.StudentInfo.InstituteId == instituteId.Value);
            }

            return await query.FirstOrDefaultAsync(t => t.UserId == id);
        }

        public async Task UpdateAsync(EditStudentDto student)
        {
            var existingStudent = await _context
                .Students.Include(s => s.StudentInfo)
                .Include(s => s.Classes)
                .FirstOrDefaultAsync(s => s.UserId == (student.StudentID ?? Guid.Empty));
            if (existingStudent is null || student is null)
                return;
            existingStudent.StudentInfo.FirstName =
                student.FirstName ?? existingStudent.StudentInfo.FirstName;
            existingStudent.StudentInfo.SecondName =
                student.SecondName ?? existingStudent.StudentInfo.SecondName;
            existingStudent.StudentInfo.PhoneNumber =
                student.PhoneNumber ?? existingStudent.StudentInfo.PhoneNumber;
            existingStudent.StudentInfo.Username =
                student.Username ?? existingStudent.StudentInfo.Username;
            existingStudent.StudentInfo.Email = student.Email ?? existingStudent.StudentInfo.Email;
            existingStudent.StudentInfo.Password =
                student.Password ?? existingStudent.StudentInfo.Password;
            if (student.DateOfBirth == null)
                existingStudent.DateOfBirth = student.DateOfBirth;

            var studentInstituteId = existingStudent.StudentInfo.InstituteId;

            if (student.ClassId.HasValue && student.ClassId != Guid.Empty)
            {
                var legacyClass = await _context.Classes.FindAsync(student.ClassId.Value);
                if (
                    legacyClass != null
                    && (
                        !studentInstituteId.HasValue
                        || legacyClass.InstituteId == studentInstituteId.Value
                    )
                )
                {
                    existingStudent.ClassId = student.ClassId;
                }
            }

            if (student.ParentId.HasValue && student.ParentId != Guid.Empty)
            {
                var parent = await _context
                    .Parents.Include(p => p.ParentInfo)
                    .FirstOrDefaultAsync(p => p.UserId == student.ParentId.Value);
                if (
                    parent != null
                    && (
                        !studentInstituteId.HasValue
                        || parent.ParentInfo?.InstituteId == studentInstituteId.Value
                    )
                )
                {
                    existingStudent.ParentId = student.ParentId;
                }
            }

            if (student.MemorizedJuz != null)
                existingStudent.MemorizedJuz = student.MemorizedJuz;

            existingStudent.TajwidLevel = student.TajwidLevel ?? existingStudent.TajwidLevel;

            if (student.sex != null)
                existingStudent.sex = student.sex;

            if (student.ClassesIds != null)
            {
                existingStudent.Classes.Clear();
                foreach (var classId in student.ClassesIds)
                {
                    var classEntity = await _context.Classes.FindAsync(classId);
                    if (
                        classEntity != null
                        && (
                            !studentInstituteId.HasValue
                            || classEntity.InstituteId == studentInstituteId.Value
                        )
                    )
                    {
                        existingStudent.Classes.Add(classEntity);
                    }
                }
            }

            await _context.SaveChangesAsync();
        }

        public async Task<IEnumerable<Student>> GetAllByInstituteAsync(Guid instituteId)
        {
            return await _context
                .Students.Include(t => t.StudentInfo)
                .Include(s => s.Classes)
                .Where(s => s.StudentInfo.InstituteId == instituteId)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<IEnumerable<Student>> GetStudentsWithWirdsAndAttendancesByInstituteAsync(
            Guid instituteId,
            Guid? classId = null,
            string? search = null
        )
        {
            var query = _context
                .Students.Include(s => s.StudentInfo)
                .Include(s => s.Classes)
                .Include(s => s.Attendances)
                .Include(s => s.wirds)
                .Where(s => s.StudentInfo.InstituteId == instituteId);

            if (classId.HasValue)
            {
                query = query.Where(s => s.Classes.Any(c => c.Id == classId.Value));
            }

            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.ToLower().Trim();
                query = query.Where(s =>
                    s.StudentInfo.FirstName.ToLower().Contains(term)
                    || s.StudentInfo.SecondName.ToLower().Contains(term)
                    || (s.StudentInfo.FirstName + " " + s.StudentInfo.SecondName)
                        .ToLower()
                        .Contains(term)
                );
            }

            return await query.AsSplitQuery().AsNoTracking().ToListAsync();
        }

        public async Task ApplyProgressDeltaAsync(
            Guid studentId,
            decimal memorizedPagesDelta,
            decimal reviewedPagesDelta
        )
        {
            if (memorizedPagesDelta == 0 && reviewedPagesDelta == 0)
                return;

            await _context
                .Students.Where(s => s.UserId == studentId)
                .ExecuteUpdateAsync(setters =>
                    setters
                        .SetProperty(
                            s => s.MemorizedPages,
                            s => s.MemorizedPages + memorizedPagesDelta
                        )
                        .SetProperty(
                            s => s.ReviewedPages,
                            s => s.ReviewedPages + reviewedPagesDelta
                        )
                );
        }

        public async Task<IEnumerable<Student>> GetStudentByInstituteIdAsyncAndClassDay(
            Guid instituteId,
            DateTime selectedDate
        )
        {
            ClassDaysEnum dayOfWeek = (ClassDaysEnum)(int)(selectedDate.DayOfWeek + 1);
            bool isPastDate = selectedDate.Date < DateTime.Today;
            var query = _context.Students.AsQueryable();

            if (isPastDate)
            {
                query = query
                    .IgnoreQueryFilters()
                    .Where(s =>
                        !s.IsDeleted
                        || s.Attendances.Any(a => a.Date.Date == selectedDate.Date)
                        || s.wirds.Any(w => w.AssignedDate.Date == selectedDate.Date)
                    );
            }

            return await query
                .Include(t => t.StudentInfo)
                .Include(s => s.Classes)
                .Include(s => s.Attendances.Where(a => a.Date.Date == selectedDate.Date))
                .Include(s => s.wirds.Where(w => w.AssignedDate.Date == selectedDate.Date))
                .Where(s =>
                    s.StudentInfo.InstituteId == instituteId
                    && (
                        s.Classes.Any(c => c.ClassDays.Any(day => day == dayOfWeek))
                        || s.Attendances.Any(a => a.Date.Date == selectedDate.Date)
                        || s.wirds.Any(w => w.AssignedDate.Date == selectedDate.Date)
                    )
                )
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<IEnumerable<Student>> GetStudentsByClassIdAsync(Guid classId)
        {
            return await _context
                .Students.Include(t => t.StudentInfo)
                .Include(s => s.Classes)
                .Include(s => s.wirds)
                .Where(s => s.Classes.Any(c => c.Id == classId))
                .AsSplitQuery()
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<IEnumerable<Student>> GetStudentsBasicByClassIdAsync(
            Guid classId,
            Guid? instituteId = null
        )
        {
            var query = _context
                .Students.Include(s => s.StudentInfo)
                .Where(s => s.Classes.Any(c => c.Id == classId));

            if (instituteId.HasValue)
            {
                query = query.Where(s => s.StudentInfo.InstituteId == instituteId.Value);
            }

            return await query
                .OrderBy(s => s.StudentInfo.FirstName)
                .ThenBy(s => s.StudentInfo.SecondName)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<bool> RestoreStudentAsync(Guid studentId, Guid? instituteId = null)
        {
            var query = _context
                .Students.IgnoreQueryFilters()
                .Include(s => s.StudentInfo)
                .AsQueryable();

            if (instituteId.HasValue)
            {
                query = query.Where(s => s.StudentInfo.InstituteId == instituteId.Value);
            }

            var student = await query.FirstOrDefaultAsync(s => s.UserId == studentId);

            if (student == null || !student.IsDeleted)
                return false;

            student.IsDeleted = false;
            student.DeletedAt = null;
            student.DeletedBy = null;
            student.RestoredAt = DateTime.UtcNow;
            student.ArchiveReason = null;

            if (student.StudentInfo != null)
            {
                student.StudentInfo.IsDeleted = false;
                student.StudentInfo.DeletedAt = null;
                student.StudentInfo.DeletedBy = null;
            }
            await _context.SaveChangesAsync();
            return true;
        }

        public async Task<IEnumerable<Student>> GetArchivedByInstituteAsync(Guid instituteId)
        {
            return await _context
                .Students.IgnoreQueryFilters()
                .Include(t => t.StudentInfo)
                .Include(s => s.Classes)
                .Where(s => s.IsDeleted && s.StudentInfo.InstituteId == instituteId)
                .OrderByDescending(s => s.DeletedAt)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<IEnumerable<Student>> GetArchivedAsync()
        {
            return await _context
                .Students.IgnoreQueryFilters()
                .Include(t => t.StudentInfo)
                .Include(s => s.Classes)
                .Where(s => s.IsDeleted)
                .OrderByDescending(s => s.DeletedAt)
                .AsNoTracking()
                .ToListAsync();
        }

        public async Task<(int activeCount, int archivedCount)> GetCountsAsync(
            Guid? instituteId = null
        )
        {
            var query = _context.Students.IgnoreQueryFilters().AsQueryable();

            if (instituteId.HasValue)
            {
                query = query.Where(s => s.StudentInfo.InstituteId == instituteId.Value);
            }

            var activeCount = await query.CountAsync(s => !s.IsDeleted);
            var archivedCount = await query.CountAsync(s => s.IsDeleted);

            return (activeCount, archivedCount);
        }

        public async Task<int> GetAutoArchivedCountAsync(Guid? instituteId = null)
        {
            var query = _context
                .Students.IgnoreQueryFilters()
                .Where(s => s.IsDeleted && s.ArchiveReason == StudentArchiveReason.AutoInactive);

            if (instituteId.HasValue)
            {
                query = query.Where(s => s.StudentInfo.InstituteId == instituteId.Value);
            }

            return await query.CountAsync();
        }

        private IQueryable<Student> BuildInactiveStudentsQuery(
            Guid instituteId,
            StudentInactivitySettings settings
        )
        {
            var cutoffDate = DateTime.UtcNow.Date.AddDays(-settings.ThresholdDays);
            var activeStatuses = settings.CountExcusedAsActive
                ? new[]
                {
                    AttendanceStatus.Present,
                    AttendanceStatus.Late,
                    AttendanceStatus.Excused,
                }
                : new[] { AttendanceStatus.Present, AttendanceStatus.Late };

            // يُعدّ الطالب نشطاً إذا سُجّل له حضور نشط أو أُسند له ورد (قرآن أو متن أو جلسة سند غير مستقبلية) خلال المدة
            var query = _context
                .Students.Where(s => s.StudentInfo.InstituteId == instituteId)
                .Where(s => s.StudentInfo.CreatedAt < cutoffDate)
                .Where(s => s.RestoredAt == null || s.RestoredAt < cutoffDate)
                .Where(s =>
                    !s.Attendances.Any(a =>
                        a.Date >= cutoffDate && activeStatuses.Contains(a.Status)
                    )
                )
                .Where(s => !s.wirds.Any(w => !w.IsUpcoming && w.AssignedDate >= cutoffDate))
                .Where(s =>
                    !_context.MatnAssignments.Any(m =>
                        m.StudentId == s.UserId && !m.IsUpcoming && m.AssignedDate >= cutoffDate
                    )
                )
                .Where(s =>
                    !_context.SanadSessions.Any(ss =>
                        ss.StudentId == s.UserId && !ss.IsUpcoming && ss.AssignedDate >= cutoffDate
                    )
                );

            if (settings.RequireRecordedAbsence)
            {
                query = query.Where(s =>
                    s.Attendances.Any(a =>
                        a.Date >= cutoffDate && a.Status == AttendanceStatus.Absent
                    )
                );
            }

            return query;
        }

        private static DateTime? MaxDate(params DateTime?[] dates)
        {
            DateTime? max = null;
            foreach (var d in dates)
            {
                if (d.HasValue && (!max.HasValue || d.Value > max.Value))
                    max = d.Value;
            }
            return max;
        }

        public async Task<List<InactiveStudentPreviewDto>> GetInactiveStudentsPreviewAsync(
            Guid instituteId,
            StudentInactivitySettings settings,
            CancellationToken ct = default
        )
        {
            var activeStatuses = settings.CountExcusedAsActive
                ? new[]
                {
                    AttendanceStatus.Present,
                    AttendanceStatus.Late,
                    AttendanceStatus.Excused,
                }
                : new[] { AttendanceStatus.Present, AttendanceStatus.Late };

            var rows = await BuildInactiveStudentsQuery(instituteId, settings)
                .AsNoTracking()
                .Select(s => new
                {
                    s.UserId,
                    FullName = (s.StudentInfo.FirstName + " " + s.StudentInfo.SecondName).Trim(),
                    ClassNames = s.Classes.Select(c => c.Name).ToList(),
                    LastAttDate = s
                        .Attendances.Where(a => activeStatuses.Contains(a.Status))
                        .Select(a => (DateTime?)a.Date)
                        .Max(),
                    LastWirdDate = s
                        .wirds.Where(w => !w.IsUpcoming)
                        .Select(w => (DateTime?)w.AssignedDate)
                        .Max(),
                    LastMatnDate = _context
                        .MatnAssignments.Where(m => m.StudentId == s.UserId && !m.IsUpcoming)
                        .Select(m => (DateTime?)m.AssignedDate)
                        .Max(),
                    LastSanadDate = _context
                        .SanadSessions.Where(ss => ss.StudentId == s.UserId && !ss.IsUpcoming)
                        .Select(ss => (DateTime?)ss.AssignedDate)
                        .Max(),
                    s.StudentInfo.CreatedAt,
                })
                .ToListAsync(ct);

            return rows.Select(r => new InactiveStudentPreviewDto(
                    r.UserId,
                    r.FullName,
                    r.ClassNames,
                    MaxDate(r.LastAttDate, r.LastWirdDate, r.LastMatnDate, r.LastSanadDate),
                    r.CreatedAt
                ))
                .ToList();
        }

        public async Task<InactivityPreviewDiagnosticsDto> GetInactivityDiagnosticsAsync(
            Guid instituteId,
            StudentInactivitySettings settings,
            CancellationToken ct = default
        )
        {
            var todayUtc = DateTime.UtcNow.Date;
            var cutoffDate = todayUtc.AddDays(-settings.ThresholdDays);

            int excludedByRequireAbsenceCount = 0;
            if (settings.RequireRecordedAbsence)
            {
                var currentCount = await BuildInactiveStudentsQuery(instituteId, settings)
                    .CountAsync(ct);
                var relaxedSettings = new StudentInactivitySettings
                {
                    AutoArchiveEnabled = settings.AutoArchiveEnabled,
                    ThresholdDays = settings.ThresholdDays,
                    CountExcusedAsActive = settings.CountExcusedAsActive,
                    RequireRecordedAbsence = false,
                };
                var relaxedCount = await BuildInactiveStudentsQuery(instituteId, relaxedSettings)
                    .CountAsync(ct);
                excludedByRequireAbsenceCount = Math.Max(0, relaxedCount - currentCount);
            }

            int protectedByExcusedCount = 0;
            if (settings.CountExcusedAsActive)
            {
                // طلاب لم يحضروا ولم يُسند لهم أي ورد منذ قبل cutoffDate،
                // لكنهم لم يُؤرشفوا فقط لوجود غياب بعذر >= cutoffDate
                var presentLateStatuses = new[]
                {
                    AttendanceStatus.Present,
                    AttendanceStatus.Late,
                };

                protectedByExcusedCount = await _context
                    .Students.AsNoTracking()
                    .Where(s => s.StudentInfo.InstituteId == instituteId)
                    .Where(s => s.StudentInfo.CreatedAt < cutoffDate)
                    .Where(s => s.RestoredAt == null || s.RestoredAt < cutoffDate)
                    .Where(s =>
                        !s.Attendances.Any(a =>
                            a.Date >= cutoffDate && presentLateStatuses.Contains(a.Status)
                        )
                    )
                    .Where(s => !s.wirds.Any(w => !w.IsUpcoming && w.AssignedDate >= cutoffDate))
                    .Where(s =>
                        !_context.MatnAssignments.Any(m =>
                            m.StudentId == s.UserId && !m.IsUpcoming && m.AssignedDate >= cutoffDate
                        )
                    )
                    .Where(s =>
                        !_context.SanadSessions.Any(ss =>
                            ss.StudentId == s.UserId
                            && !ss.IsUpcoming
                            && ss.AssignedDate >= cutoffDate
                        )
                    )
                    .Where(s =>
                        s.Attendances.Any(a =>
                            a.Date >= cutoffDate && a.Status == AttendanceStatus.Excused
                        )
                    )
                    .CountAsync(ct);
            }

            // أحدث نشاط (حضور أو ورد) للطلاب الذين ما زالوا ضمن المدة
            var activeStatuses = settings.CountExcusedAsActive
                ? new[]
                {
                    AttendanceStatus.Present,
                    AttendanceStatus.Late,
                    AttendanceStatus.Excused,
                }
                : new[] { AttendanceStatus.Present, AttendanceStatus.Late };

            var activitySnapshots = await _context
                .Students.AsNoTracking()
                .Where(s => s.StudentInfo.InstituteId == instituteId)
                .Where(s => s.StudentInfo.CreatedAt < cutoffDate)
                .Where(s => s.RestoredAt == null || s.RestoredAt < cutoffDate)
                .Select(s => new
                {
                    LastAtt = s
                        .Attendances.Where(a => activeStatuses.Contains(a.Status))
                        .Select(a => (DateTime?)a.Date)
                        .Max(),
                    LastWird = s
                        .wirds.Where(w => !w.IsUpcoming)
                        .Select(w => (DateTime?)w.AssignedDate)
                        .Max(),
                    LastMatn = _context
                        .MatnAssignments.Where(m => m.StudentId == s.UserId && !m.IsUpcoming)
                        .Select(m => (DateTime?)m.AssignedDate)
                        .Max(),
                    LastSanad = _context
                        .SanadSessions.Where(ss => ss.StudentId == s.UserId && !ss.IsUpcoming)
                        .Select(ss => (DateTime?)ss.AssignedDate)
                        .Max(),
                })
                .ToListAsync(ct);

            var approachingDates = activitySnapshots
                .Select(x => MaxDate(x.LastAtt, x.LastWird, x.LastMatn, x.LastSanad))
                .Where(d => d.HasValue && d.Value.Date >= cutoffDate)
                .ToList();

            int nearestCount = 0;
            DateTime? nearestDate = null;
            int? nearestDaysSince = null;
            int? nearestDaysRemaining = null;

            var staleThreshold = todayUtc.AddDays(-14);
            var staleDates = approachingDates
                .Where(d => d.HasValue && d.Value.Date <= staleThreshold)
                .Select(d => d!.Value.Date)
                .ToList();

            if (staleDates.Count > 0)
            {
                var oldest = staleDates.Min();
                nearestDate = oldest;
                nearestCount = staleDates.Count(d => d <= oldest.AddDays(3));
                nearestDaysSince = Math.Max(0, (todayUtc - oldest).Days);
                nearestDaysRemaining = Math.Max(1, settings.ThresholdDays - nearestDaysSince.Value);
            }

            return new InactivityPreviewDiagnosticsDto(
                excludedByRequireAbsenceCount,
                protectedByExcusedCount,
                nearestCount,
                nearestDate,
                nearestDaysSince,
                nearestDaysRemaining
            );
        }

        public async Task<int> ArchiveInactiveStudentsAsync(
            Guid instituteId,
            StudentInactivitySettings settings,
            CancellationToken ct = default
        )
        {
            var studentsToArchive = await BuildInactiveStudentsQuery(instituteId, settings)
                .Include(s => s.StudentInfo)
                .Include(s => s.Classes)
                .ToListAsync(ct);

            if (studentsToArchive.Count == 0)
                return 0;

            var nowUtc = DateTime.UtcNow;
            foreach (var student in studentsToArchive)
            {
                student.Classes.Clear();
                student.ClassId = null;
                student.IsDeleted = true;
                student.DeletedAt = nowUtc;
                student.DeletedBy = null;
                student.ArchiveReason = StudentArchiveReason.AutoInactive;

                if (student.StudentInfo != null)
                {
                    student.StudentInfo.IsDeleted = true;
                    student.StudentInfo.DeletedAt = nowUtc;
                    student.StudentInfo.DeletedBy = null;
                }
            }

            await _context.SaveChangesAsync(ct);
            return studentsToArchive.Count;
        }
    }
}
