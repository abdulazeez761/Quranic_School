using System;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Settings;

namespace Hafiz.Application.Interfaces.Services
{
    public interface IInstituteSettingsService
    {
        Task<InstituteSettingsSnapshot> GetAsync(Guid instituteId, CancellationToken ct = default);

        Task UpdateStudentInactivityAsync(
            Guid instituteId,
            UpdateStudentInactivitySettingsDto dto,
            Guid updatedByUserId,
            CancellationToken ct = default
        );

        Task UpdateAttendanceAsync(
            Guid instituteId,
            UpdateAttendanceSettingsDto dto,
            Guid updatedByUserId,
            CancellationToken ct = default
        );

        Task EnsureExistsAsync(Guid instituteId, CancellationToken ct = default);

        void InvalidateCache(Guid instituteId);
    }
}
