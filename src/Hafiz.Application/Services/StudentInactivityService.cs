using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Settings;
using Hafiz.Application.Interfaces.Repositories;
using Hafiz.Application.Interfaces.Services;
using Hafiz.Domain.Entities;
using Hafiz.Repositories.Interfaces;
using Microsoft.Extensions.Logging;

namespace Hafiz.Application.Services
{
    public class StudentInactivityService : IStudentInactivityService
    {
        private readonly IInstituteSettingsRepository _settingsRepository;
        private readonly IInstituteSettingsService _settingsService;
        private readonly IStudentRepository _studentRepository;
        private readonly ILogger<StudentInactivityService> _logger;

        public StudentInactivityService(
            IInstituteSettingsRepository settingsRepository,
            IInstituteSettingsService settingsService,
            IStudentRepository studentRepository,
            ILogger<StudentInactivityService> logger
        )
        {
            _settingsRepository = settingsRepository;
            _settingsService = settingsService;
            _studentRepository = studentRepository;
            _logger = logger;
        }

        public async Task<List<InactiveStudentPreviewDto>> PreviewAsync(
            Guid instituteId,
            UpdateStudentInactivitySettingsDto? draftOverride = null,
            CancellationToken ct = default
        )
        {
            var criteria = await ResolveCriteriaAsync(instituteId, draftOverride, ct);
            return await _studentRepository.GetInactiveStudentsPreviewAsync(
                instituteId,
                criteria,
                ct
            );
        }

        public async Task<InactivityPreviewResultDto> PreviewWithDiagnosticsAsync(
            Guid instituteId,
            UpdateStudentInactivitySettingsDto? draftOverride = null,
            CancellationToken ct = default
        )
        {
            var criteria = await ResolveCriteriaAsync(instituteId, draftOverride, ct);
            var students = await _studentRepository.GetInactiveStudentsPreviewAsync(
                instituteId,
                criteria,
                ct
            );
            var diagnostics = await _studentRepository.GetInactivityDiagnosticsAsync(
                instituteId,
                criteria,
                ct
            );
            return new InactivityPreviewResultDto(students, diagnostics);
        }

        private async Task<StudentInactivitySettings> ResolveCriteriaAsync(
            Guid instituteId,
            UpdateStudentInactivitySettingsDto? draftOverride,
            CancellationToken ct
        )
        {
            if (draftOverride != null)
            {
                return new StudentInactivitySettings
                {
                    AutoArchiveEnabled = draftOverride.AutoArchiveEnabled,
                    ThresholdDays = Math.Clamp(draftOverride.ThresholdDays, 7, 365),
                    CountExcusedAsActive = draftOverride.CountExcusedAsActive,
                    RequireRecordedAbsence = draftOverride.RequireRecordedAbsence,
                };
            }

            var snapshot = await _settingsService.GetAsync(instituteId, ct);
            return new StudentInactivitySettings
            {
                AutoArchiveEnabled = snapshot.StudentInactivity.AutoArchiveEnabled,
                ThresholdDays = snapshot.StudentInactivity.ThresholdDays,
                CountExcusedAsActive = snapshot.StudentInactivity.CountExcusedAsActive,
                RequireRecordedAbsence = snapshot.StudentInactivity.RequireRecordedAbsence,
            };
        }

        public async Task<int> ArchiveForInstituteAsync(
            Guid instituteId,
            CancellationToken ct = default
        )
        {
            var settings = await _settingsRepository.GetOrCreateByInstituteIdAsync(instituteId, ct);
            var archivedCount = await _studentRepository.ArchiveInactiveStudentsAsync(
                instituteId,
                settings.StudentInactivity,
                ct
            );

            await _settingsRepository.UpdateLastAutoArchiveRunAsync(
                instituteId,
                DateTime.UtcNow,
                ct
            );
            _settingsService.InvalidateCache(instituteId);

            _logger.LogInformation(
                "تمت أرشفة {Count} طالب غير نشط للمركز {InstituteId}",
                archivedCount,
                instituteId
            );

            return archivedCount;
        }

        public async Task<int> ProcessAllInstitutesAsync(CancellationToken ct = default)
        {
            var enabledSettings = await _settingsRepository.GetEnabledForAutoArchiveAsync(ct);
            var totalArchived = 0;
            var todayUtc = DateTime.UtcNow.Date;

            foreach (var settings in enabledSettings)
            {
                if (ct.IsCancellationRequested)
                    break;

                // منع التشغيل المزدوج في نفس اليوم عند إعادة تشغيل الخادم
                if (settings.StudentInactivity.LastRunAtUtc?.Date == todayUtc)
                    continue;

                try
                {
                    var archivedCount = await _studentRepository.ArchiveInactiveStudentsAsync(
                        settings.InstituteId,
                        settings.StudentInactivity,
                        ct
                    );

                    await _settingsRepository.UpdateLastAutoArchiveRunAsync(
                        settings.InstituteId,
                        DateTime.UtcNow,
                        ct
                    );
                    _settingsService.InvalidateCache(settings.InstituteId);

                    totalArchived += archivedCount;

                    _logger.LogInformation(
                        "أرشفة تلقائية للمركز {InstituteId}: تم نقل {Count} طالب إلى الأرشيف",
                        settings.InstituteId,
                        archivedCount
                    );
                }
                catch (Exception ex) when (!ct.IsCancellationRequested)
                {
                    // فشل مركز واحد لا يمنع معالجة بقية المراكز
                    _logger.LogError(
                        ex,
                        "فشل تنفيذ الأرشفة التلقائية للطلاب غير النشطين في المركز {InstituteId}",
                        settings.InstituteId
                    );
                }
            }

            return totalArchived;
        }
    }
}
