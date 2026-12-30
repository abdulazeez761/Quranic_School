using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Hafiz.DTOs.Attendance;

namespace Hafiz.Services.Interfaces
{
    public interface IStudentAttendanceService
    {
        Task<(bool Success, string ErrorMessage)> AttendStudent(
            SaveStudentAttendanceDto saveAttendanceDto
        );

        Task<IEnumerable<StudentAttendanceDto>> GetStudentsByClass(Guid classId, DateTime date);

        /// <summary>
        /// Marks the student as Present for the given class and date when auto-attendance is enabled
        /// for the institute. Preserves existing Present/Late records and upgrades missing/Pending/Absent/Excused.
        /// Returns true if attendance was newly created or updated to Present.
        /// </summary>
        Task<bool> EnsureStudentMarkedPresentAsync(
            Guid studentId,
            Guid classId,
            DateTime date,
            Guid? instituteId = null
        );
    }
}
