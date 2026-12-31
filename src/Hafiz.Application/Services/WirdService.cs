using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Wird;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Common.Helper;
using Hafiz.DTOs.Reports;
using Hafiz.Models;
using Hafiz.Repositories.Interfaces;
using Hafiz.Services.Interfaces;
using Microsoft.AspNetCore.Http;

namespace Hafiz.Services
{
    public class WirdService : IWirdService
    {
        private readonly IWirdRepository _wirdRepository;
        private readonly IStudentRepository _studentRepository;
        private readonly IStudentAttendanceService _studentAttendanceService;
        private readonly IPointsActivityDispatcher _pointsDispatcher;

        public WirdService(
            IWirdRepository wirdRepository,
            IStudentRepository studentRepository,
            IStudentAttendanceService studentAttendanceService,
            IPointsActivityDispatcher pointsDispatcher
        )
        {
            _wirdRepository = wirdRepository;
            _studentRepository = studentRepository;
            _studentAttendanceService = studentAttendanceService;
            _pointsDispatcher = pointsDispatcher;
        }

        public async Task<(bool IsSuccess, string Message)> AddWirdAsync(AssignWirdsBatchDto dto)
        {
            if (dto == null || dto.Wirds == null || !dto.Wirds.Any())
                return (false, "لا توجد أوراد مدخلة لحفظها.");

            var student = await _studentRepository.GetStudentBasicByIdAsync(dto.StudentId);
            if (student == null)
                return (false, "تعذر العثور على بيانات الطالب.");

            // 1. فحص إتمام الحفظ إذا كان ضمن الأوراد ورد "حفظ جديد"
            var memorizationWird = dto.Wirds.FirstOrDefault(w =>
                w.Type == AssignmentType.Memorization
            );
            if (memorizationWird != null && WirdPageCalculator.IsHafiz(student))
            {
                return (
                    false,
                    "تنبيه: الطالب قد أتم حفظ القرآن الكريم كاملاً. لا يمكن إضافة وِرد حفظ جديد."
                );
            }

            decimal totalMemDelta = 0;
            decimal totalRevDelta = 0;
            DateTime assignedDate = dto.AssignedDate ?? DateTime.Now;

            // 2. تجهيز الأوراد وحساب إجمالي الـ Delta لصفحات الحفظ والمراجعة
            foreach (var wird in dto.Wirds)
            {
                if (wird.Id == Guid.Empty)
                    wird.Id = Guid.NewGuid();
                wird.StudentId = dto.StudentId;
                wird.ClassId = dto.ClassId;
                wird.AssignedDate = assignedDate;

                if (wird.IsUpcoming)
                {
                    wird.Status = AssignmentStatus.notSet;
                    wird.IsCompleted = false;
                }
                // إذا تم تقييم الورد (ليست حالته notSet) يصبح مكتملاً
                if (wird.Status != AssignmentStatus.notSet)
                {
                    wird.IsCompleted = true;
                    wird.IsUpcoming = false;
                }

                // حساب مساهمة هذا الورد في صفحات الحفظ أو المراجعة
                var (memDelta, revDelta) = ProgressContribution(wird);
                totalMemDelta += memDelta;
                totalRevDelta += revDelta;
            }

            // 3. تنفيذ الحفظ وتحديث صفحات الطالب دفعة واحدة داخل معاملة ذرية موحدة
            var result = await _wirdRepository.AddWirdsBatchAtomicAsync(
                dto.Wirds,
                dto.StudentId,
                totalMemDelta,
                totalRevDelta
            );

            // 3b. احتساب نقاط الأوراد المحفوظة تلقائياً عبر محرك النقاط
            if (result.IsSuccess)
            {
                foreach (var wird in dto.Wirds)
                {
                    await _pointsDispatcher.OnWirdSavedAsync(wird, student.StudentInfo?.InstituteId);
                }
            }

            // 4. تسجيل حضور الطالب تلقائياً إذا تضمنت الدفعة ورداً لليوم (ليس ورداً قادماً فقط)
            if (
                result.IsSuccess
                && dto.ClassId.HasValue
                && dto.ClassId.Value != Guid.Empty
                && dto.Wirds.Any(w => !w.IsUpcoming)
            )
            {
                var markedPresent = await _studentAttendanceService.EnsureStudentMarkedPresentAsync(
                    dto.StudentId,
                    dto.ClassId.Value,
                    assignedDate,
                    student.StudentInfo?.InstituteId
                );

                if (markedPresent)
                {
                    return (true, $"{result.Message} (تم تسجيل حضور الطالب تلقائياً)");
                }
            }

            return result;
        }

        public async Task<(bool IsSuccess, string Message)> UpdateWirdAsync(
            WirdAssignment wird,
            Guid? instituteId = null
        )
        {
            var existing = await _wirdRepository.GetWirdByID(wird.Id, instituteId);
            if (existing == null)
                return (false, "تعذر العثور على بيانات الورد المطلوب.");

            var (oldMem, oldRev) = ProgressContribution(existing);

            // Block memorization edits that would exceed the Quran for an already-hafiz student.
            // Compare against the student's total minus this wird's old memorization contribution
            // so editing a wird that's already counted doesn't falsely trip the limit.
            if (wird.Type == AssignmentType.Memorization)
            {
                var student = await _studentRepository.GetStudentBasicByIdAsync(
                    wird.StudentId,
                    instituteId
                );
                if (student != null)
                {
                    decimal totalExcludingThis =
                        WirdPageCalculator.TotalMemorizedPages(student) - oldMem;
                    if (totalExcludingThis >= WirdPageCalculator.TotalQuranPages)
                    {
                        return (
                            false,
                            "تنبيه: الطالب قد أتم حفظ القرآن الكريم كاملاً. لا يمكن إضافة وِرد حفظ جديد."
                        );
                    }
                }
            }

            var (newMem, newRev) = ProgressContribution(wird);
            bool isUpdated = await _wirdRepository.UpdateWirdWithProgressDeltaAsync(
                wird,
                newMem - oldMem,
                newRev - oldRev,
                instituteId
            );

            if (isUpdated)
            {
                if (wird.StudentId == Guid.Empty)
                    wird.StudentId = existing.StudentId;
                wird.IsCompleted = wird.Status != AssignmentStatus.notSet;
                await _pointsDispatcher.OnWirdSavedAsync(
                    wird,
                    instituteId ?? existing.Student?.StudentInfo?.InstituteId
                );
            }

            return (
                isUpdated,
                isUpdated
                    ? "Wird has been successfully updated!"
                    : "Failed to update wird. No changes were made."
            );
        }

        public async Task<bool> DeleteWirdAssignment(Guid id, Guid? instituteId = null)
        {
            var wird = await _wirdRepository.GetWirdByID(id, instituteId);
            if (wird == null)
                return false;

            var (memDelta, revDelta) = ProgressContribution(wird);
            var deleted = await _wirdRepository.DeleteWirdWithProgressDeltaAsync(
                id,
                -memDelta,
                -revDelta,
                instituteId
            );

            if (deleted)
            {
                await _pointsDispatcher.OnWirdDeletedAsync(
                    wird,
                    instituteId ?? wird.Student?.StudentInfo?.InstituteId
                );
            }

            return deleted;
        }

        public async Task<WirdAssignment?> GetWirdAssignmentByIdAsync(
            Guid id,
            Guid? instituteId = null
        )
        {
            return await _wirdRepository.GetWirdByID(id, instituteId);
        }

        public async Task<List<WirdAssignment>?> GetWirdAssignmentsByClassIdAsync(
            Guid classID,
            string? fromDate,
            string? toDate
        )
        {
            DateTime from = string.IsNullOrEmpty(fromDate)
                ? DateTime.Today
                : DateTime.Parse(fromDate).Date;

            DateTime to = string.IsNullOrEmpty(toDate)
                ? DateTime.Today
                : DateTime.Parse(toDate).Date;

            return await _wirdRepository.GetWirdAssignmentsByClassIdAsync(classID, from, to);
        }

        public async Task<bool> UpdateStatus(
            Guid Id,
            AssignmentStatus status,
            Guid? instituteId = null
        )
        {
            var wird = await _wirdRepository.GetWirdByID(Id, instituteId);
            if (wird == null)
                return false;

            var (oldMem, oldRev) = ProgressContribution(wird);

            var updatedWird = new WirdAssignment
            {
                Type = wird.Type,
                Amount = wird.Amount,
                AmountUnit = wird.AmountUnit,
                EquivalentPages = wird.EquivalentPages,
                Status = status,
                IsCompleted = status != AssignmentStatus.notSet,
                IsUpcoming = status == AssignmentStatus.notSet,
            };
            var (newMem, newRev) = ProgressContribution(updatedWird);

            var updated = await _wirdRepository.UpdateStatusWithProgressDeltaAsync(
                Id,
                status,
                newMem - oldMem,
                newRev - oldRev,
                instituteId
            );

            if (updated)
            {
                wird.Status = status;
                wird.IsCompleted = status != AssignmentStatus.notSet;
                wird.IsUpcoming = status == AssignmentStatus.notSet;
                await _pointsDispatcher.OnWirdSavedAsync(
                    wird,
                    instituteId ?? wird.Student?.StudentInfo?.InstituteId
                );
            }

            return updated;
        }

        public async Task<bool> UpdateWirdNote(Guid Id, string Note, Guid? instituteId = null)
        {
            var wird = await _wirdRepository.GetWirdByID(Id, instituteId);
            if (wird == null)
                return false;

            return await _wirdRepository.UpdateNote(Id, Note, instituteId);
        }

        // تقرير صفحة العرض: الإحصائيات والترتيب تُحسب على كامل النتائج، أمّا التفاصيل
        // فتُجلب صفحة واحدة فقط مُرقّمة من قاعدة البيانات (لا نجلب كل الأسطر لعرض صفحة).
        public async Task<WirdReportViewModel> GetWirdReportAsync(WirdReportFilterDto filter)
        {
            var pageItems = await _wirdRepository.GetWirdReportDetailsPageAsync(filter);
            var stats = await BuildStatsAsync(filter);

            return new WirdReportViewModel
            {
                Filter = filter,
                Stats = stats,
                TopStudents = filter.ShowRankings
                    ? await BuildRankingsAsync(filter)
                    : new List<StudentRankingRow>(),
                Details = pageItems.Select(BuildDetailRow).ToList(),
                // إجمالي الأسطر لترقيم الصفحات = إحصاء التقرير الكلي.
                TotalCount = stats.TotalAssignments,
            };
        }

        // تقرير التصدير: نفس الإحصائيات مع كل الأسطر التفصيلية المطابقة (بدون ترقيم).
        public async Task<WirdReportViewModel> GetWirdReportForExportAsync(
            WirdReportFilterDto filter
        )
        {
            var allItems = await _wirdRepository.GetWirdReportDetailsAsync(filter);
            var stats = await BuildStatsAsync(filter);

            return new WirdReportViewModel
            {
                Filter = filter,
                Stats = stats,
                Details = allItems.Select(BuildDetailRow).ToList(),
                TotalCount = stats.TotalAssignments,
            };
        }

        private async Task<WirdReportStatsDto> BuildStatsAsync(WirdReportFilterDto filter)
        {
            var (total, completed, upcoming, totalPages, completedPages) =
                await _wirdRepository.GetWirdReportAggregatesAsync(filter);

            return new WirdReportStatsDto
            {
                TotalAssignments = total,
                CompletedCount = completed,
                PendingCount = total - completed,
                UpcomingCount = upcoming,
                TotalEquivalentPages = totalPages,
                CompletedEquivalentPages = completedPages,
            };
        }

        private async Task<List<StudentRankingRow>> BuildRankingsAsync(WirdReportFilterDto filter)
        {
            var source = await _wirdRepository.GetWirdReportRankingSourceAsync(filter);

            return source
                .GroupBy(r => r.StudentId)
                .Select(g =>
                {
                    var first = g.First();
                    return new StudentRankingRow
                    {
                        StudentId = g.Key,
                        FullName = $"{first.FirstName} {first.SecondName}".Trim(),
                        ClassName = first.ClassNames is { Count: > 0 } names
                            ? string.Join("، ", names)
                            : string.Empty,
                        TotalWirds = g.Count(),
                        CompletedWirds = g.Count(r => r.IsCompleted),
                        TotalPages = g.Where(r => r.IsCompleted)
                            .Sum(r =>
                                WirdPageCalculator.ToPages(
                                    r.Amount,
                                    r.AmountUnit,
                                    r.EquivalentPages
                                )
                            ),
                    };
                })
                .OrderByDescending(r => r.CompletionRate)
                .ThenByDescending(r => r.TotalPages)
                .ThenByDescending(r => r.CompletedWirds)
                .Take(10)
                .ToList();
        }

        private static WirdReportDetailRow BuildDetailRow(WirdAssignment w) =>
            new()
            {
                WirdId = w.Id,
                StudentId = w.StudentId,
                StudentName = StudentFullName(w),
                ClassName = WirdClassName(w),
                Type = w.Type,
                Amount = w.Amount,
                AmountUnit = w.AmountUnit,
                EquivalentPages = WirdPageCalculator.ToPages(w),
                Description = BuildDescription(w),
                AssignedDate = w.AssignedDate,
                IsCompleted = w.Status != AssignmentStatus.notSet,
                IsUpcoming = w.IsUpcoming,
                Status = w.Status,
                Note = w.Note,
            };

        private static string StudentFullName(WirdAssignment w) =>
            w.Student?.StudentInfo is { } info
                ? $"{info.FirstName} {info.SecondName}"
                : string.Empty;

        // الحلقة المعروضة هي حلقة الورد نفسه؛ الأوراد القديمة بلا ClassId تعود لحلقات الطالب.
        private static string WirdClassName(WirdAssignment w) =>
            w.Class is { } wirdClass ? wirdClass.Name
            : w.Student?.Classes is { Count: > 0 } classes
                ? string.Join("، ", classes.Select(c => c.Name))
            : string.Empty;

        /// <summary>يبني وصفاً مقروءاً للورد: نطاق السور إن وُجد، وإلا الكمية والوحدة.</summary>
        private static string BuildDescription(WirdAssignment w)
        {
            if (w.FromSurah != null || w.ToSurah != null)
            {
                var from =
                    w.FromSurah != null
                        ? $"{Formatting.GetLocalizedSurahName(w.FromSurah.Value)}{(string.IsNullOrEmpty(w.FromAyah) ? "" : $" ({w.FromAyah})")}"
                        : "";
                var to =
                    w.ToSurah != null
                        ? $"{Formatting.GetLocalizedSurahName(w.ToSurah.Value)}{(w.ToAyah != null ? $" ({w.ToAyah})" : "")}"
                        : "";
                if (!string.IsNullOrEmpty(from) && !string.IsNullOrEmpty(to))
                    return $"من {from} إلى {to}";
                return !string.IsNullOrEmpty(from) ? from : to;
            }

            if (w.Amount != null)
            {
                var unit = w.AmountUnit switch
                {
                    WirdUnit.Pages => "صفحة",
                    WirdUnit.Ayahs => "آية",
                    WirdUnit.Juz => "جزء",
                    _ => "",
                };
                return $"{w.Amount:0.##} {unit}".Trim();
            }

            return "";
        }

        private static (decimal memorized, decimal reviewed) ProgressContribution(
            WirdAssignment wird
        )
        {
            decimal pages = WirdPageCalculator.ToPages(wird);
            if (pages <= 0 || wird.Status == AssignmentStatus.notSet)
                return (0m, 0m);

            return wird.Type switch
            {
                AssignmentType.Memorization => (pages, 0m),
                AssignmentType.Revision => (0m, pages),
                _ => (0m, 0m),
            };
        }
    }
}
