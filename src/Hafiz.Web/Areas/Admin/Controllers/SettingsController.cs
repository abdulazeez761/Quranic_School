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
            bool runArchiveNow = false,
            CancellationToken ct = default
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

            if (model.StudentInactivity.AutoArchiveEnabled && runArchiveNow)
            {
                var archivedCount = await _inactivityService.ArchiveForInstituteAsync(
                    instituteId.Value,
                    ct
                );

                TempData["SuccessMessage"] =
                    archivedCount > 0
                        ? $"تم حفظ الإعدادات وأرشفة {archivedCount} طالب غير نشط وإزالتهم من جميع الحلقات فوراً."
                        : "تم حفظ إعدادات الأرشفة التلقائية، ولم يتم العثور على طلاب مطابقين للأرشفة حالياً.";
            }
            else
            {
                TempData["SuccessMessage"] = "تم حفظ إعدادات أرشفة الطلاب غير النشطين بنجاح.";

                if (model.StudentInactivity.AutoArchiveEnabled)
                {
                    var preview = await _inactivityService.PreviewWithDiagnosticsAsync(
                        instituteId.Value,
                        null,
                        ct
                    );

                    if (preview.Students.Count > 0)
                    {
                        TempData["InfoMessage"] =
                            $"يوجد حالياً {preview.Students.Count} طالب مطابق لشروط الأرشفة. ستتم أرشفتهم تلقائياً في الفحص اليومي (03:00 صباحاً)، أو يمكنك الضغط على «تشغيل الأرشفة الآن» لتنفيذها فوراً.";
                    }
                    else
                    {
                        var hints = BuildDiagnosticHints(
                            preview.Diagnostics,
                            model.StudentInactivity.ThresholdDays
                        );
                        if (!string.IsNullOrEmpty(hints))
                        {
                            TempData["InfoMessage"] =
                                $"الأرشفة التلقائية مفعّلة ولا يوجد طلاب مطابقون اليوم. {hints}";
                        }
                    }
                }
            }

            return RedirectToAction(nameof(Index));
        }

        private static string BuildDiagnosticHints(
            InactivityPreviewDiagnosticsDto diagnostics,
            int thresholdDays
        )
        {
            var parts = new System.Collections.Generic.List<string>();

            if (diagnostics.ExcludedByRequireAbsenceCount > 0)
            {
                parts.Add(
                    $"خيار «اشتراط وجود غياب مسجّل» يستثني حالياً {diagnostics.ExcludedByRequireAbsenceCount} طالب توقف تسجيل حضورهم وغيابهم قبل أكثر من {thresholdDays} يوماً."
                );
            }

            if (diagnostics.ProtectedByExcusedCount > 0)
            {
                parts.Add(
                    $"خيار «اعتبار الغياب بعذر نشاطاً» يستثني حالياً {diagnostics.ProtectedByExcusedCount} طالب لم يحضروا ولم يُسند لهم أي ورد منذ أكثر من {thresholdDays} يوماً ولكن سُجّل لهم عذر حديث."
                );
            }

            if (
                diagnostics.NearestInactiveCount > 0
                && diagnostics.NearestLastActiveDate.HasValue
                && diagnostics.NearestDaysSinceActive.HasValue
                && diagnostics.NearestDaysRemaining.HasValue
            )
            {
                parts.Add(
                    $"أقرب الطلاب للانقطاع: {diagnostics.NearestInactiveCount} طالب آخر نشاط (حضور/ورد) لهم بتاريخ {diagnostics.NearestLastActiveDate.Value:yyyy-MM-dd} (منذ {diagnostics.NearestDaysSinceActive.Value} يوماً — يتبقى {diagnostics.NearestDaysRemaining.Value} يوماً للوصول إلى حد {thresholdDays} يوماً)."
                );
            }

            return string.Join(" ", parts);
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

            var previewResult = await _inactivityService.PreviewWithDiagnosticsAsync(
                instituteId.Value,
                draft,
                ct
            );
            var students = previewResult.Students;
            var diag = previewResult.Diagnostics;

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
                    diagnostics = new
                    {
                        excludedByRequireAbsenceCount = diag.ExcludedByRequireAbsenceCount,
                        protectedByExcusedCount = diag.ProtectedByExcusedCount,
                        nearestInactiveCount = diag.NearestInactiveCount,
                        nearestLastActiveDate = diag.NearestLastActiveDate.HasValue
                            ? diag.NearestLastActiveDate.Value.ToString("yyyy-MM-dd")
                            : null,
                        nearestDaysSinceActive = diag.NearestDaysSinceActive,
                        nearestDaysRemaining = diag.NearestDaysRemaining,
                    },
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
