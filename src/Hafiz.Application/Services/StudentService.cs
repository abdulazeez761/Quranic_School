using Hafiz.Application.Interfaces;
using Hafiz.Common.Helper;
using Hafiz.DTOs;
using Hafiz.DTOs.Student;
using Hafiz.DTOs.Wird;
using Hafiz.Models;
using Hafiz.Models.enums;
using Hafiz.Repositories.Interfaces;
using Hafiz.Services.Interfaces;

namespace Hafiz.Services
{
    public class StudentService : IStudentService
    {
        private readonly IStudentRepository _studentRepository;
        private readonly IUserRepository _UserRepo;
        private readonly IClassService _classService;
        private readonly IWirdRepository _wirdRepository;
        private readonly IPasswordHasher _passwordHasher;
        private readonly IParentNoteRepository _parentNoteRepository;

        public StudentService(
            IStudentRepository studentRepository,
            IUserRepository userRepository,
            IClassService classService,
            IWirdRepository wirdRepository,
            IPasswordHasher passwordHasher,
            IParentNoteRepository parentNoteRepository
        )
        {
            _studentRepository = studentRepository;
            _UserRepo = userRepository;
            _classService = classService;
            _wirdRepository = wirdRepository;
            _passwordHasher = passwordHasher;
            _parentNoteRepository = parentNoteRepository;
        }

        public async Task<(bool Success, string ErrorMessage)> AddAsync(
            RegisterStudentDto student,
            Guid? instituteId = null
        )
        {
            if (student is null)
                throw new ArgumentNullException(nameof(student));
            User? isUserExist = await _UserRepo.GetByUsernameAsync(student.Username);
            if (isUserExist is not null)
                return (false, "اسم المستخدم مستخدم بالفعل");
            if (student.Password != student.ConfirmPassword)
                return (false, "كلمة المرور وتأكيدها غير متطابقين.");

            try
            {
                User user = new User
                {
                    Username = student.Username,
                    FirstName = student.FirstName,
                    SecondName = student.SecondName,
                    Email = student.Email,
                    PhoneNumber = student.PhoneNumber,
                    Password = _passwordHasher.HashPassword(student.Password),
                    Role = student.Role,
                    InstituteId = instituteId,
                };
                var studentClasses = new List<Class>();
                var classesFromDb = await _classService.ViewClasses();

                foreach (var id in student.ClassesIds)
                {
                    var matchedClass = classesFromDb.FirstOrDefault(c => c.Id == id);
                    if (matchedClass != null)
                    {
                        studentClasses.Add(matchedClass);
                    }
                }

                Student studentEntity = new Student
                {
                    UserId = user.Id,
                    DateOfBirth = student.DateOfBirth,
                    ClassId = (student.ClassId == Guid.Empty) ? null : student.ClassId,
                    ParentId = (student.ParentId == Guid.Empty) ? null : student.ParentId,
                    MemorizedJuz = student.MemorizedJuz,
                    TajwidLevel = student.TajwidLevel.Value,
                    Classes = studentClasses,
                    sex = student.sex,
                };
                await _studentRepository.AddAsync(user, studentEntity);
            }
            catch (Exception ex)
            {
                return (false, ex.Message);
            }
            return (true, "تم التسجيل بنجاح");
        }

        public Task<bool> DeleteAsync(Guid id, Guid? instituteId = null)
        {
            return _studentRepository.DeleteAsync(id, instituteId);
        }

        public Task<bool> RestoreStudentAsync(Guid studentId, Guid? instituteId = null)
        {
            return _studentRepository.RestoreStudentAsync(studentId, instituteId);
        }

        public async Task<StudentDto?> GetByIdAsync(Guid id, Guid? instituteId = null)
        {
            Student? student = await _studentRepository.GetByIdAsync(id, instituteId);
            if (student is null)
                return null;
            StudentDto studentDto = new StudentDto
            {
                Username = student.StudentInfo.Username,
                FirstName = student.StudentInfo.FirstName,
                SecondName = student.StudentInfo.SecondName,
                Email = student.StudentInfo.Email,
                PhoneNumber = student.StudentInfo.PhoneNumber,
                DateOfBirth = student.DateOfBirth,
                sex = student.sex,
                ClassId = student.ClassId,
                ParentId = student.ParentId,
                MemorizedJuz = student.MemorizedJuz,
                TajwidLevel = student.TajwidLevel,
                ClassesIds = student.Classes.Select(c => c.Id).ToList(),
            };
            return studentDto;
        }

        public Task<IEnumerable<Student>> GetAllAsync()
        {
            return _studentRepository.GetAllAsync();
        }

        public Task<IEnumerable<Student>> GetAllByInstituteAsync(Guid instituteId)
        {
            return _studentRepository.GetAllByInstituteAsync(instituteId);
        }

        public Task<IEnumerable<Student>> GetStudentsWithWirdsAndAttendancesByInstituteAsync(
            Guid instituteId,
            Guid? classId = null,
            string? search = null
        )
        {
            return _studentRepository.GetStudentsWithWirdsAndAttendancesByInstituteAsync(
                instituteId,
                classId,
                search
            );
        }

        public async Task<IEnumerable<StudentReportRow>> GetStudentReportsByInstituteAsync(
            Guid instituteId,
            Guid? classId = null,
            string? search = null,
            string? sortBy = null,
            string? sortOrder = null
        )
        {
            var students =
                await _studentRepository.GetStudentsWithWirdsAndAttendancesByInstituteAsync(
                    instituteId,
                    classId,
                    search
                );

            var unreadNotesCounts =
                await _parentNoteRepository.GetUnreadNotesCountByStudentIdsAsync(
                    students.Select(s => s.UserId)
                );

            var reportRows = new List<StudentReportRow>();
            foreach (var student in students)
            {
                var attendanceList = student.Attendances.ToList();
                var wirdsList = student.wirds.ToList();

                int totalAtt = attendanceList.Count;
                int presentCount = attendanceList.Count(a =>
                    a.Status == AttendanceStatus.Present || a.Status == AttendanceStatus.Late
                );

                var totalMemorizedPages = WirdPageCalculator.TotalMemorizedPages(student);
                var (juz, _) = WirdPageCalculator.SplitJuzAndPages(totalMemorizedPages);
                var totalTajwidPages = WirdPageCalculator.TotalTajwidPages(student);

                var age = DateTime.Today.Year - student.DateOfBirth.Year;
                if (student.DateOfBirth.Date > DateTime.Today.AddYears(-age))
                    age--;

                var lastAssignedWird =
                    wirdsList
                        .Where(w => !w.IsUpcoming)
                        .Select(w => (DateTime?)w.AssignedDate)
                        .Max()
                    ?? wirdsList.Select(w => (DateTime?)w.AssignedDate).Max();

                var lastCompletedWird = wirdsList
                    .Where(w => w.Status != AssignmentStatus.notSet || w.IsCompleted)
                    .Select(w => (DateTime?)w.AssignedDate)
                    .Max();

                var lastActiveAttendance = attendanceList
                    .Where(a =>
                        a.Status == AttendanceStatus.Present || a.Status == AttendanceStatus.Late
                    )
                    .Select(a => (DateTime?)a.Date)
                    .Max();

                DateTime? lastActivityDate = (lastAssignedWird, lastActiveAttendance) switch
                {
                    (DateTime w, DateTime a) => w.Date >= a.Date ? w : a,
                    (DateTime w, null) => w,
                    (null, DateTime a) => a,
                    _ => null,
                };

                bool isInactiveWarning;
                if (lastActivityDate.HasValue)
                {
                    isInactiveWarning = (DateTime.Today - lastActivityDate.Value.Date).TotalDays > 20;
                }
                else
                {
                    var baselineDate = student.RestoredAt ?? student.StudentInfo.CreatedAt;
                    isInactiveWarning = (DateTime.Today - baselineDate.Date).TotalDays > 20;
                }

                reportRows.Add(
                    new StudentReportRow
                    {
                        StudentId = student.UserId,
                        FullName =
                            $"{student.StudentInfo.FirstName} {student.StudentInfo.SecondName}",
                        ClassName = string.Join(", ", student.Classes.Select(c => c.Name)),
                        TotalMemorizedPages = totalMemorizedPages,
                        MemorizedJuz = juz,
                        ReviewedPages = student.ReviewedPages,
                        TajwidPages = totalTajwidPages,
                        TotalWirds = wirdsList.Count,
                        CompletedWirds = wirdsList.Count(w =>
                            w.Status != AssignmentStatus.notSet || w.IsCompleted
                        ),
                        AttendanceRate =
                            totalAtt > 0 ? Math.Round((double)presentCount / totalAtt * 100, 1) : 0,
                        TotalAttendance = totalAtt,
                        IsHafiz = WirdPageCalculator.IsHafiz(student),
                        TajwidLevel = student.TajwidLevel,
                        Age = age,
                        LastWirdDate = lastAssignedWird,
                        LastCompletedWirdDate = lastCompletedWird,
                        LastAttendanceDate = lastActiveAttendance,
                        IsInactiveWarning = isInactiveWarning,
                        UnreadNotesCount = unreadNotesCounts.TryGetValue(
                            student.UserId,
                            out var unreadCount
                        )
                            ? unreadCount
                            : 0,
                    }
                );
            }

            reportRows = (sortBy?.ToLower(), sortOrder?.ToLower()) switch
            {
                ("memorization", "asc") => reportRows.OrderBy(r => r.TotalMemorizedPages).ToList(),
                ("memorization", _) => reportRows
                    .OrderByDescending(r => r.TotalMemorizedPages)
                    .ToList(),
                ("tajwid", "asc") => reportRows.OrderBy(r => r.TajwidPages).ToList(),
                ("tajwid", _) => reportRows.OrderByDescending(r => r.TajwidPages).ToList(),
                ("attendance", "asc") => reportRows.OrderBy(r => r.AttendanceRate).ToList(),
                ("attendance", _) => reportRows.OrderByDescending(r => r.AttendanceRate).ToList(),
                ("name", "desc") => reportRows.OrderByDescending(r => r.FullName).ToList(),
                ("name", _) => reportRows.OrderBy(r => r.FullName).ToList(),
                _ => reportRows.OrderByDescending(r => r.TotalMemorizedPages).ToList(),
            };

            return reportRows;
        }

        public Task UpdateAsync(EditStudentDto student)
        {
            if (student is null)
                throw new ArgumentNullException(nameof(student));
            if (!string.IsNullOrEmpty(student.Password))
                student.Password = _passwordHasher.HashPassword(student.Password);
            return _studentRepository.UpdateAsync(student);
        }

        public async Task<IEnumerable<Student>> GetStudentsByClassID(Guid? classID)
        {
            if (classID == null)
                return new List<Student>();
            return await _studentRepository.GetStudentsByClassIdAsync(classID.Value);
        }

        public async Task<IEnumerable<Student>> GetStudentsBasicByClassIdAsync(
            Guid classId,
            Guid? instituteId = null
        )
        {
            if (classId == Guid.Empty)
                return new List<Student>();
            return await _studentRepository.GetStudentsBasicByClassIdAsync(classId, instituteId);
        }

        // Student Portal Methods
        public async Task<Student?> GetStudentByUserIdAsync(Guid userId)
        {
            return await _studentRepository.GetByIdAsync(userId);
        }

        public async Task<Student?> GetStudentByIdAsync(Guid studentId, Guid? instituteId = null)
        {
            return await _studentRepository.GetByIdAsync(studentId, instituteId);
        }

        public async Task<Student?> GetStudentWithClassesAsync(Guid studentId, Guid? instituteId = null)
        {
            return await _studentRepository.GetStudentWithClassesAsync(studentId, instituteId);
        }

        public async Task<IEnumerable<StudentAttendance>> GetStudentAttendanceAsync(Guid studentId)
        {
            var student = await _studentRepository.GetByIdAsync(studentId);
            return student?.Attendances ?? new List<StudentAttendance>();
        }

        public async Task<IEnumerable<WirdAssignment>> GetStudentWirdsAsync(Guid studentId)
        {
            var student = await _studentRepository.GetByIdAsync(studentId);
            return student?.wirds ?? new List<WirdAssignment>();
        }

        public async Task<PaginatedWirdsResponse> GetStudentWirdsPaginatedAsync(
            Guid studentId,
            int pageNumber = 1,
            int pageSize = 5,
            bool? isCompleted = null,
            AssignmentType? assignmentType = null,
            bool? isUpcoming = null
        )
        {
            if (pageNumber < 1)
                pageNumber = 1;
            if (pageSize < 1)
                pageSize = 5;

            var (wirds, totalCount, completedCount, pendingCount, upcomingCount) =
                await _wirdRepository.GetWirdAssignmentsByStudentIdPaginatedAsync(
                    studentId,
                    pageNumber,
                    pageSize,
                    isCompleted,
                    assignmentType,
                    isUpcoming
                );

            return new PaginatedWirdsResponse(
                wirds,
                pageNumber,
                pageSize,
                totalCount,
                completedCount,
                pendingCount,
                upcomingCount
            );
        }

        public Task<IEnumerable<Student>> GetStudentByInstituteIdAsyncAndClassDay(
            Guid instituteId,
            DateTime selectedDate
        )
        {
            return _studentRepository.GetStudentByInstituteIdAsyncAndClassDay(
                instituteId,
                selectedDate
            );
        }

        public Task<IEnumerable<Student>> GetArchivedByInstituteAsync(Guid instituteId)
        {
            return _studentRepository.GetArchivedByInstituteAsync(instituteId);
        }

        public Task<IEnumerable<Student>> GetArchivedAsync()
        {
            return _studentRepository.GetArchivedAsync();
        }

        public Task<(int activeCount, int archivedCount)> GetCountsAsync(Guid? instituteId = null)
        {
            return _studentRepository.GetCountsAsync(instituteId);
        }

        public Task<int> GetAutoArchivedCountAsync(Guid? instituteId = null)
        {
            return _studentRepository.GetAutoArchivedCountAsync(instituteId);
        }
    }
}
