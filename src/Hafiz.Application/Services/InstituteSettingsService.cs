using System;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Settings;
using Hafiz.Application.Interfaces.Repositories;
using Hafiz.Application.Interfaces.Services;
using Hafiz.Domain.Entities;
using Microsoft.Extensions.Caching.Memory;

namespace Hafiz.Application.Services
{
    public class InstituteSettingsService : IInstituteSettingsService
    {
        private readonly IInstituteSettingsRepository _repository;
        private readonly IMemoryCache _cache;

        private static string GetCacheKey(Guid instituteId) => $"institute-settings:{instituteId}";

        public InstituteSettingsService(IInstituteSettingsRepository repository, IMemoryCache cache)
        {
            _repository = repository;
            _cache = cache;
        }

        public async Task<InstituteSettingsSnapshot> GetAsync(
            Guid instituteId,
            CancellationToken ct = default
        )
        {
            var snapshot = await _cache.GetOrCreateAsync(
                GetCacheKey(instituteId),
                async entry =>
                {
                    entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(30);
                    entry.SlidingExpiration = TimeSpan.FromMinutes(10);

                    var entity = await _repository.GetOrCreateByInstituteIdAsync(instituteId, ct);
                    return MapToSnapshot(entity);
                }
            );

            return snapshot!;
        }

        public async Task UpdateStudentInactivityAsync(
            Guid instituteId,
            UpdateStudentInactivitySettingsDto dto,
            Guid updatedByUserId,
            CancellationToken ct = default
        )
        {
            if (dto.ThresholdDays < 7 || dto.ThresholdDays > 365)
            {
                throw new ArgumentOutOfRangeException(
                    nameof(dto.ThresholdDays),
                    "مدة عدم النشاط يجب أن تكون بين 7 و 365 يوماً."
                );
            }

            var entity = await _repository.GetOrCreateByInstituteIdAsync(instituteId, ct);

            entity.StudentInactivity.AutoArchiveEnabled = dto.AutoArchiveEnabled;
            entity.StudentInactivity.ThresholdDays = dto.ThresholdDays;
            entity.StudentInactivity.CountExcusedAsActive = dto.CountExcusedAsActive;
            entity.StudentInactivity.RequireRecordedAbsence = dto.RequireRecordedAbsence;
            entity.UpdatedAtUtc = DateTime.UtcNow;
            entity.UpdatedBy = updatedByUserId;

            await _repository.UpdateAsync(entity, ct);
            InvalidateCache(instituteId);
        }

        public async Task UpdateAttendanceAsync(
            Guid instituteId,
            UpdateAttendanceSettingsDto dto,
            Guid updatedByUserId,
            CancellationToken ct = default
        )
        {
            var entity = await _repository.GetOrCreateByInstituteIdAsync(instituteId, ct);

            entity.Attendance.AutoMarkPresentOnWird = dto.AutoMarkPresentOnWird;
            entity.UpdatedAtUtc = DateTime.UtcNow;
            entity.UpdatedBy = updatedByUserId;

            await _repository.UpdateAsync(entity, ct);
            InvalidateCache(instituteId);
        }

        public async Task EnsureExistsAsync(Guid instituteId, CancellationToken ct = default)
        {
            await _repository.GetOrCreateByInstituteIdAsync(instituteId, ct);
        }

        public void InvalidateCache(Guid instituteId)
        {
            _cache.Remove(GetCacheKey(instituteId));
        }

        private static InstituteSettingsSnapshot MapToSnapshot(InstituteSettings entity)
        {
            var inactivity = entity.StudentInactivity ?? new StudentInactivitySettings();
            var attendance = entity.Attendance ?? new AttendanceSettings();

            return new InstituteSettingsSnapshot(
                entity.InstituteId,
                new StudentInactivitySettingsSnapshot(
                    inactivity.AutoArchiveEnabled,
                    inactivity.ThresholdDays,
                    inactivity.CountExcusedAsActive,
                    inactivity.RequireRecordedAbsence,
                    inactivity.LastRunAtUtc
                ),
                new AttendanceSettingsSnapshot(attendance.AutoMarkPresentOnWird),
                entity.UpdatedAtUtc
            );
        }
    }
}
