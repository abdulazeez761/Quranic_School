using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Hafiz.DTOs;
using Hafiz.DTOs.Student;
using Hafiz.Models;
using Hafiz.Models.enums;

namespace Hafiz.Services.Interfaces
{
    public interface IStudentService
    {
        public Task<IEnumerable<Student>> GetAllAsync();
        public Task<IEnumerable<Student>> GetAllByInstituteAsync(Guid instituteId);
        public Task<IEnumerable<Student>> GetStudentsWithWirdsAndAttendancesByInstituteAsync(Guid instituteId, Guid? classId = null, string? search = null);
        public Task<IEnumerable<StudentReportRow>> GetStudentReportsByInstituteAsync(Guid instituteId, Guid? classId = null, string? search = null, string? sortBy = null, string? sortOrder = null);
        public Task<(bool Success, string ErrorMessage)> AddAsync(
            RegisterStudentDto student,
            Guid? instituteId = null
        );
        public Task<bool> DeleteAsync(Guid id, Guid? instituteId = null);
        public Task<bool> RestoreStudentAsync(Guid studentId, Guid? instituteId = null);
        public Task<StudentDto?> GetByIdAsync(Guid id, Guid? instituteId = null);

        public Task UpdateAsync(EditStudentDto student);
        public Task<IEnumerable<Student>> GetStudentsByClassID(Guid? classID);
        public Task<IEnumerable<Student>> GetStudentsBasicByClassIdAsync(Guid classId, Guid? instituteId = null);

        // Student Portal Methods
        public Task<Student?> GetStudentByUserIdAsync(Guid userId);
        public Task<Student?> GetStudentByIdAsync(Guid studentId, Guid? instituteId = null);
        public Task<Student?> GetStudentWithClassesAsync(Guid studentId, Guid? instituteId = null);
        public Task<IEnumerable<StudentAttendance>> GetStudentAttendanceAsync(Guid studentId);
        public Task<IEnumerable<WirdAssignment>> GetStudentWirdsAsync(Guid studentId);
        public Task<Hafiz.DTOs.Wird.PaginatedWirdsResponse> GetStudentWirdsPaginatedAsync(
            Guid studentId,
            int pageNumber = 1,
            int pageSize = 5,
            bool? isCompleted = null,
            AssignmentType? assignmentType = null,
            bool? isUpcoming = null
        );
        public Task<IEnumerable<Student>> GetStudentByInstituteIdAsyncAndClassDay(
            Guid instituteId,
            DateTime dayOfWeek
        );
        public Task<IEnumerable<Student>> GetArchivedByInstituteAsync(Guid instituteId);
        public Task<IEnumerable<Student>> GetArchivedAsync();
        public Task<(int activeCount, int archivedCount)> GetCountsAsync(Guid? instituteId = null);
        public Task<int> GetAutoArchivedCountAsync(Guid? instituteId = null);
    }
}
