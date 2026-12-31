using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Points;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;

namespace Hafiz.Application.Interfaces.Services.Points;

public interface IPointsSeasonService
{
    /// <summary>
    /// Returns the currently active season for the institute, automatically closing an expired
    /// season and creating the next season if configured. Safe and idempotent under concurrent calls.
    /// </summary>
    Task<PointsSeason> EnsureActiveSeasonAsync(Guid instituteId, DateTime? nowUtc = null, CancellationToken ct = default);

    Task<PointsSeasonDto?> GetActiveSeasonDtoAsync(Guid instituteId, CancellationToken ct = default);
    Task<List<PointsSeasonDto>> GetInstituteSeasonsAsync(Guid instituteId, CancellationToken ct = default);

    Task<(bool Success, string Message, PointsSeasonDto? Season)> CreateSeasonAsync(
        Guid instituteId,
        CreatePointsSeasonDto dto,
        Guid createdByUserId,
        CancellationToken ct = default
    );

    Task<(bool Success, string Message)> UpdateSeasonAsync(
        Guid instituteId,
        Guid seasonId,
        UpdatePointsSeasonDto dto,
        CancellationToken ct = default
    );

    Task<(bool Success, string Message, PointsSeasonDto? NextSeason)> CloseAndStartNextSeasonAsync(
        Guid instituteId,
        Guid seasonId,
        Guid performedByUserId,
        CancellationToken ct = default
    );

    /// <summary>
    /// Idempotent batch job invoked by background scheduler to transition expired seasons across all institutes.
    /// </summary>
    Task<int> ProcessExpiredSeasonsAsync(DateTime? nowUtc = null, CancellationToken ct = default);
}

public interface ILeaderboardService
{
    Task<LeaderboardPageDto> GetInstituteLeaderboardAsync(
        Guid instituteId,
        Guid? seasonId = null,
        PointsActivityCategory? category = null,
        int page = 1,
        int pageSize = 20,
        Guid? currentStudentId = null,
        CancellationToken ct = default
    );

    Task<PublicLeaderboardDto?> GetPublicLeaderboardByTokenAsync(
        string token,
        CancellationToken ct = default
    );

    Task<Guid?> ResolvePublicInstituteIdByTokenAsync(
        string token,
        CancellationToken ct = default
    );
}
