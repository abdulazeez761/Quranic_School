using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Points;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;

namespace Hafiz.Application.Interfaces.Repositories;

public interface IPointsSeasonRepository
{
    Task<PointsSeason?> GetActiveSeasonAsync(Guid instituteId, CancellationToken ct = default);
    Task<PointsSeason?> GetByIdAsync(Guid seasonId, Guid instituteId, CancellationToken ct = default);
    Task<List<PointsSeasonDto>> GetInstituteSeasonsAsync(Guid instituteId, CancellationToken ct = default);
    Task<PointsSeason> AddAsync(PointsSeason season, CancellationToken ct = default);
    Task UpdateAsync(PointsSeason season, CancellationToken ct = default);
    Task<bool> CloseSeasonAtomicallyAsync(Guid seasonId, Guid instituteId, DateTime closedAtUtc, CancellationToken ct = default);
    Task<List<PointsSeason>> GetExpiredActiveSeasonsAsync(DateTime nowUtc, CancellationToken ct = default);
    Task<int?> GetStudentRankInSeasonAsync(Guid instituteId, Guid seasonId, Guid studentId, CancellationToken ct = default);
    Task<(List<LeaderboardEntryDto> Entries, int TotalCount)> GetOverallLeaderboardPageAsync(
        Guid instituteId,
        Guid seasonId,
        int page,
        int pageSize,
        Guid? currentStudentId = null,
        CancellationToken ct = default
    );
    Task<(List<LeaderboardEntryDto> Entries, int TotalCount)> GetCategoryLeaderboardPageAsync(
        Guid instituteId,
        Guid seasonId,
        PointsActivityCategory category,
        int page,
        int pageSize,
        Guid? currentStudentId = null,
        CancellationToken ct = default
    );
    Task<List<PublicLeaderboardRowDto>> GetPublicLeaderboardTopAsync(
        Guid instituteId,
        Guid seasonId,
        int topCount,
        LeaderboardDisplayNameMode displayNameMode,
        CancellationToken ct = default
    );
}
