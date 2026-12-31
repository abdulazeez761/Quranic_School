using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Hafiz.Data;
using Hafiz.DTOs.Attendance;
using Hafiz.Models;
using Hafiz.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Hafiz.Repositories
{
    public class StudentAttendanceRepository : IStudentAttendanceRepository
    {
        private readonly ApplicationDbContext _context;

        public StudentAttendanceRepository(ApplicationDbContext context)
        {
            _context = context;
        }

        public async Task AddStudentAttendance(StudentAttendance attendanceInfo)
        {
            attendanceInfo.Date = attendanceInfo.Date.Date;
            _context.StudentAttendances.Add(attendanceInfo);
            await _context.SaveChangesAsync();
        }

        public async Task<StudentAttendance?> GetAttendanceByClassIdAndDateAndStudentId(
            Guid classId,
            DateTime date,
            Guid StudentId
        )
        {
            var targetDate = date.Date;
            var nextDate = targetDate.AddDays(1);
            var attendance = await _context.StudentAttendances.FirstOrDefaultAsync(att =>
                att.StudentId == StudentId
                && att.ClassId == classId
                && att.Date >= targetDate
                && att.Date < nextDate
            );
            return attendance;
        }

        public async Task<IEnumerable<StudentAttendanceDto>> GetStudentsByClassId(
            Guid classId,
            DateTime date
        )
        {
            bool isPastDate = date.Date < DateTime.Today;
            var query = _context.Students.AsQueryable();
            if (isPastDate)
            {
                query = query
                    .IgnoreQueryFilters()
                    .Where(t =>
                        !t.IsDeleted
                        || t.Attendances.Any(a => a.Date.Date == date.Date && a.ClassId == classId)
                    );
            }

            return await query
                .Where(t =>
                    t.Classes.Any(c => c.Id == classId)
                    || (isPastDate && t.Attendances.Any(a => a.Date.Date == date.Date && a.ClassId == classId))
                )
                .Select(t => new StudentAttendanceDto
                {
                    Id = t.UserId,
                    FirstName = t.StudentInfo.FirstName,
                    SecondName = t.StudentInfo.SecondName,
                    PrevAttendance = t
                        .Attendances.Where(a => a.Date == date.Date && a.ClassId == classId)
                        .Select(a => new PreviousStudentAttendanceDto
                        {
                            StudentId = a.StudentId,
                            Status = (int)a.Status,
                            ClassId = a.ClassId,
                            Date = a.Date,
                        })
                        .FirstOrDefault(),
                })
                .ToListAsync();
        }

        public async Task UpdateStudentAttendance(StudentAttendance attendanceInfo)
        {
            var currentAttendance = await _context.StudentAttendances.FirstOrDefaultAsync(t =>
                t.Id == attendanceInfo.Id
            );
            if (currentAttendance is null)
                return;
            currentAttendance.Status = attendanceInfo.Status;

            await _context.SaveChangesAsync();
        }

        public async Task<List<StudentAttendance>> GetRecentAttendanceForStudentAsync(
            Guid studentId,
            DateTime fromDateInclusive,
            DateTime toDateInclusive,
            System.Threading.CancellationToken ct = default
        )
        {
            var from = fromDateInclusive.Date;
            var toExclusive = toDateInclusive.Date.AddDays(1);

            return await _context
                .StudentAttendances.AsNoTracking()
                .Where(a => a.StudentId == studentId && a.Date >= from && a.Date < toExclusive)
                .OrderByDescending(a => a.Date)
                .ToListAsync(ct);
        }
    }
}
