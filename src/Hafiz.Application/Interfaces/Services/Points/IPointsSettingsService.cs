using System;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Points;

namespace Hafiz.Application.Interfaces.Services.Points;

public interface IPointsSettingsService
{
    Task<PointsSettingsSnapshot> GetAsync(Guid instituteId, CancellationToken ct = default);
    Task<PointsSettingsSnapshot?> GetByPublicTokenAsync(string token, CancellationToken ct = default);
    Task UpdateEngineOptionsAsync(Guid instituteId, UpdatePointsEngineOptionsDto dto, Guid updatedByUserId, CancellationToken ct = default);
    Task UpdateSeasonOptionsAsync(Guid instituteId, UpdatePointsSeasonOptionsDto dto, Guid updatedByUserId, CancellationToken ct = default);
    Task UpdateLeaderboardOptionsAsync(Guid instituteId, UpdateLeaderboardOptionsDto dto, Guid updatedByUserId, CancellationToken ct = default);
    Task<string> RegeneratePublicTokenAsync(Guid instituteId, Guid updatedByUserId, CancellationToken ct = default);
    Task EnsureInitializedAsync(Guid instituteId, CancellationToken ct = default);
    void InvalidateCache(Guid instituteId);
}
