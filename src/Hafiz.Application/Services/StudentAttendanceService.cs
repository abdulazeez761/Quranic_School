using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Hafiz.Application.Interfaces.Services;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.DTOs.Attendance;
using Hafiz.Models;
using Hafiz.Repositories.Interfaces;
using Hafiz.Services.Interfaces;
using Microsoft.Extensions.Logging;

namespace Hafiz.Services
{
    public class StudentAttendanceService : IStudentAttendanceService
    {
        private readonly IStudentAttendanceRepository _studentAttendanceRepository;
        private readonly IInstituteSettingsService _instituteSettingsService;
        private readonly IPointsActivityDispatcher _pointsDispatcher;
        private readonly ILogger<StudentAttendanceService> _logger;

        public StudentAttendanceService(
            IStudentAttendanceRepository studentAttendanceRepository,
            IInstituteSettingsService instituteSettingsService,
            IPointsActivityDispatcher pointsDispatcher,
            ILogger<StudentAttendanceService> logger
        )
        {
            _studentAttendanceRepository = studentAttendanceRepository;
            _instituteSettingsService = instituteSettingsService;
            _pointsDispatcher = pointsDispatcher;
            _logger = logger;
        }

        public async Task<(bool Success, string ErrorMessage)> AttendStudent(
            SaveStudentAttendanceDto saveAttendanceDto
        )
        {
            if (saveAttendanceDto == null)
                return (false, "لم يتم تلقي اي بيانات");

            var checkIfAttendanceExist =
                await _studentAttendanceRepository.GetAttendanceByClassIdAndDateAndStudentId(
                    saveAttendanceDto.ClassID,
                    saveAttendanceDto.Date,
                    saveAttendanceDto.StudentID
                );
            StudentAttendance studentAttendance = new StudentAttendance
            {
                Id = Guid.NewGuid(),
                StudentId = saveAttendanceDto.StudentID,
                ClassId = saveAttendanceDto.ClassID,
                Date = saveAttendanceDto.Date,
                Status = saveAttendanceDto.Status,
            };

            if (checkIfAttendanceExist != null)
            {
                try
                {
                    studentAttendance.Id = checkIfAttendanceExist.Id;
                    await _studentAttendanceRepository.UpdateStudentAttendance(studentAttendance);
                    await _pointsDispatcher.OnAttendanceRecordedAsync(studentAttendance);
                    return (true, " تم التحديث");
                }
                catch (Exception ex)
                {
                    return (false, "فشل اثناء تحديث بيانات الطالب" + ex.Message);
                }
            }

            try
            {
                await _studentAttendanceRepository.AddStudentAttendance(studentAttendance);
                await _pointsDispatcher.OnAttendanceRecordedAsync(studentAttendance);
                return (true, " تم التسجيل");
            }
            catch (Exception ex)
            {
                return (false, "" + ex.Message);
            }
        }

        public async Task<IEnumerable<StudentAttendanceDto>> GetStudentsByClass(
            Guid classId,
            DateTime date
        )
        {
            return await _studentAttendanceRepository.GetStudentsByClassId(classId, date);
        }

        public async Task<bool> EnsureStudentMarkedPresentAsync(
            Guid studentId,
            Guid classId,
            DateTime date,
            Guid? instituteId = null
        )
        {
            if (studentId == Guid.Empty || classId == Guid.Empty)
                return false;

            try
            {
                if (instituteId.HasValue)
                {
                    var settings = await _instituteSettingsService.GetAsync(instituteId.Value);
                    if (!settings.Attendance.AutoMarkPresentOnWird)
                        return false;
                }

                var attendanceDate = date.Date;
                var existing =
                    await _studentAttendanceRepository.GetAttendanceByClassIdAndDateAndStudentId(
                        classId,
                        attendanceDate,
                        studentId
                    );

                if (existing == null)
                {
                    var autoAttendance = new StudentAttendance
                    {
                        Id = Guid.NewGuid(),
                        StudentId = studentId,
                        ClassId = classId,
                        Date = attendanceDate,
                        Status = AttendanceStatus.Present,
                    };
                    await _studentAttendanceRepository.AddStudentAttendance(autoAttendance);
                    await _pointsDispatcher.OnAttendanceRecordedAsync(autoAttendance, instituteId);
                    return true;
                }

                // نحافظ على "حاضر" و"متأخر" كما سجلهما المعلم ولا نستبدلهما
                if (
                    existing.Status == AttendanceStatus.Present
                    || existing.Status == AttendanceStatus.Late
                )
                {
                    return false;
                }

                existing.Status = AttendanceStatus.Present;
                await _studentAttendanceRepository.UpdateStudentAttendance(existing);
                await _pointsDispatcher.OnAttendanceRecordedAsync(existing, instituteId);
                return true;
            }
            catch (Exception ex)
            {
                _logger.LogWarning(
                    ex,
                    "فشل تسجيل الحضور التلقائي للطالب {StudentId} في الحلقة {ClassId} بتاريخ {Date}",
                    studentId,
                    classId,
                    date.Date
                );
                return false;
            }
        }
    }
}
