using System;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Settings;
using Hafiz.Application.Interfaces.Services;
using Hafiz.Services.Interfaces;
using Hafiz.Web.Helpers;
using Hafiz.Web.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hafiz.Areas.Admin.Controllers
{
    [Area("Admin")]
    [Authorize(Roles = "Admin")]
    public class SettingsController : Controller
    {
        private readonly IInstituteSettingsService _settingsService;
        private readonly IStudentInactivityService _inactivityService;
        private readonly IStudentService _studentService;

        public SettingsController(
            IInstituteSettingsService settingsService,
            IStudentInactivityService inactivityService,
            IStudentService studentService
        )
        {
            _settingsService = settingsService;
            _inactivityService = inactivityService;
            _studentService = studentService;
        }

        private Guid? GetInstituteId()
        {
            var claim = User.FindFirstValue("InstituteId");
            return Guid.TryParse(claim, out var id) ? id : null;
        }

        private Guid? GetUserId()
        {
            var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(claim, out var id) ? id : null;
        }

        [HttpGet]
        public async Task<IActionResult> Index(CancellationToken ct)
        {
            var instituteId = GetInstituteId();
            if (!instituteId.HasValue)
                return Forbid();

            var snapshot = await _settingsService.GetAsync(instituteId.Value, ct);
            var autoArchivedCount = await _studentService.GetAutoArchivedCountAsync(
                instituteId.Value
            );
            var vm = MapToViewModel(snapshot, autoArchivedCount);
            return View(vm);
        }

        [HttpPost]
        public async Task<IActionResult> UpdateStudentInactivity(
            InstituteSettingsViewModel model,
            CancellationToken ct
        )
        {
            var instituteId = GetInstituteId();
            var userId = GetUserId();
            if (!instituteId.HasValue || !userId.HasValue)
                return Forbid();

            if (!ModelState.IsValid)
            {
                var current = await _settingsService.GetAsync(instituteId.Value, ct);
                model.Attendance = new UpdateAttendanceSettingsDto
                {
                    AutoMarkPresentOnWird = current.Attendance.AutoMarkPresentOnWird,
                };
                model.LastAutoArchiveRunAtLocal = current.StudentInactivity.LastRunAtUtc.HasValue
                    ? current.StudentInactivity.LastRunAtUtc.Value.ToUserTime(HttpContext)
                    : null;
                model.UpdatedAtLocal = current.UpdatedAtUtc.ToUserTime(HttpContext);
                model.AutoArchivedStudentsCount = await _studentService.GetAutoArchivedCountAsync(
                    instituteId.Value
                );
                return View("Index", model);
            }

            await _settingsService.UpdateStudentInactivityAsync(
                instituteId.Value,
                model.StudentInactivity,
                userId.Value,
                ct
            );

            TempData["SuccessMessage"] = "تم حفظ إعدادات أرشفة الطلاب غير النشطين بنجاح.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        public async Task<IActionResult> UpdateAttendance(
            InstituteSettingsViewModel model,
            CancellationToken ct
        )
        {
            var instituteId = GetInstituteId();
            var userId = GetUserId();
            if (!instituteId.HasValue || !userId.HasValue)
                return Forbid();

            await _settingsService.UpdateAttendanceAsync(
                instituteId.Value,
                model.Attendance,
                userId.Value,
                ct
            );

            TempData["SuccessMessage"] = "تم حفظ إعدادات الحضور والغياب بنجاح.";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> PreviewInactiveStudents(
            int thresholdDays = 30,
            bool countExcusedAsActive = true,
            bool requireRecordedAbsence = false,
            bool useSaved = false,
            CancellationToken ct = default
        )
        {
            var instituteId = GetInstituteId();
            if (!instituteId.HasValue)
                return Forbid();

            UpdateStudentInactivitySettingsDto? draft = null;
            int appliedDays;
            bool appliedExcused;
            bool appliedRequireAbsence;

            if (useSaved)
            {
                var snapshot = await _settingsService.GetAsync(instituteId.Value, ct);
                appliedDays = snapshot.StudentInactivity.ThresholdDays;
                appliedExcused = snapshot.StudentInactivity.CountExcusedAsActive;
                appliedRequireAbsence = snapshot.StudentInactivity.RequireRecordedAbsence;
            }
            else
            {
                appliedDays = Math.Clamp(thresholdDays, 7, 365);
                appliedExcused = countExcusedAsActive;
                appliedRequireAbsence = requireRecordedAbsence;
                draft = new UpdateStudentInactivitySettingsDto
                {
                    ThresholdDays = appliedDays,
                    CountExcusedAsActive = appliedExcused,
                    RequireRecordedAbsence = appliedRequireAbsence,
                };
            }

            var students = await _inactivityService.PreviewAsync(instituteId.Value, draft, ct);

            var payload = students.Select(s => new
            {
                studentId = s.StudentId,
                fullName = s.FullName,
                classes = s.ClassNames,
                lastActiveDate = s.LastActiveDate.HasValue
                    ? s.LastActiveDate.Value.ToString("yyyy-MM-dd")
                    : null,
                createdAt = s.CreatedAt.ToUserTime(HttpContext).ToString("yyyy-MM-dd"),
            });

            return Json(
                new
                {
                    count = students.Count,
                    thresholdDays = appliedDays,
                    countExcusedAsActive = appliedExcused,
                    requireRecordedAbsence = appliedRequireAbsence,
                    students = payload,
                }
            );
        }

        [HttpPost]
        public async Task<IActionResult> RunInactivityArchiveNow(CancellationToken ct)
        {
            var instituteId = GetInstituteId();
            if (!instituteId.HasValue)
                return Forbid();

            var archivedCount = await _inactivityService.ArchiveForInstituteAsync(
                instituteId.Value,
                ct
            );

            TempData["SuccessMessage"] =
                archivedCount > 0
                    ? $"تمت أرشفة {archivedCount} طالب غير نشط وإزالتهم من جميع الحلقات بنجاح."
                    : "لم يتم العثور على طلاب غير نشطين مطابقين للإعدادات المحفوظة حالياً.";

            return RedirectToAction(nameof(Index));
        }

        private InstituteSettingsViewModel MapToViewModel(
            InstituteSettingsSnapshot snapshot,
            int autoArchivedStudentsCount
        )
        {
            return new InstituteSettingsViewModel
            {
                StudentInactivity = new UpdateStudentInactivitySettingsDto
                {
                    AutoArchiveEnabled = snapshot.StudentInactivity.AutoArchiveEnabled,
                    ThresholdDays = snapshot.StudentInactivity.ThresholdDays,
                    CountExcusedAsActive = snapshot.StudentInactivity.CountExcusedAsActive,
                    RequireRecordedAbsence = snapshot.StudentInactivity.RequireRecordedAbsence,
                },
                Attendance = new UpdateAttendanceSettingsDto
                {
                    AutoMarkPresentOnWird = snapshot.Attendance.AutoMarkPresentOnWird,
                },
                LastAutoArchiveRunAtLocal = snapshot.StudentInactivity.LastRunAtUtc.HasValue
                    ? snapshot.StudentInactivity.LastRunAtUtc.Value.ToUserTime(HttpContext)
                    : null,
                UpdatedAtLocal = snapshot.UpdatedAtUtc.ToUserTime(HttpContext),
                AutoArchivedStudentsCount = autoArchivedStudentsCount,
            };
        }
    }
}
