using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Settings;

namespace Hafiz.Application.Interfaces.Services
{
    public interface IStudentInactivityService
    {
        Task<List<InactiveStudentPreviewDto>> PreviewAsync(
            Guid instituteId,
            UpdateStudentInactivitySettingsDto? draftOverride = null,
            CancellationToken ct = default
        );

        Task<InactivityPreviewResultDto> PreviewWithDiagnosticsAsync(
            Guid instituteId,
            UpdateStudentInactivitySettingsDto? draftOverride = null,
            CancellationToken ct = default
        );

        Task<int> ArchiveForInstituteAsync(Guid instituteId, CancellationToken ct = default);

        Task<int> ProcessAllInstitutesAsync(CancellationToken ct = default);
    }
}
