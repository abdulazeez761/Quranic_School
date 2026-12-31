using System;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.Common;
using Hafiz.Application.DTO.Points;
using Hafiz.Application.Interfaces.Repositories;
using Hafiz.Application.Interfaces.Services.Points;

namespace Hafiz.Application.Services.Points;

public class PointsQueryService : IPointsQueryService
{
    private readonly IPointsLedgerRepository _ledgerRepository;
    private readonly IPointsSeasonService _seasonService;
    private readonly IPointsSeasonRepository _seasonRepository;
    private readonly IPointsSettingsService _settingsService;

    public PointsQueryService(
        IPointsLedgerRepository ledgerRepository,
        IPointsSeasonService seasonService,
        IPointsSeasonRepository seasonRepository,
        IPointsSettingsService settingsService
    )
    {
        _ledgerRepository = ledgerRepository;
        _seasonService = seasonService;
        _seasonRepository = seasonRepository;
        _settingsService = settingsService;
    }

    public async Task<StudentPointsBalanceDto> GetStudentBalanceAsync(
        Guid instituteId,
        Guid studentId,
        CancellationToken ct = default
    )
    {
        var balance = await _ledgerRepository.GetBalanceAsync(instituteId, studentId, ct);
        var activeSeason = await _seasonService.EnsureActiveSeasonAsync(instituteId, null, ct);

        decimal seasonPoints = 0m;
        int? rank = null;

        if (activeSeason != null)
        {
            var standing = await _ledgerRepository.GetSeasonStandingAsync(
                instituteId,
                activeSeason.Id,
                studentId,
                ct
            );
            seasonPoints = standing?.SeasonPoints ?? 0m;

            if (standing != null)
            {
                rank = await _seasonRepository.GetStudentRankInSeasonAsync(
                    instituteId,
                    activeSeason.Id,
                    studentId,
                    ct
                );
            }
        }

        return new StudentPointsBalanceDto
        {
            StudentId = studentId,
            InstituteId = instituteId,
            LifetimePoints = balance?.LifetimePoints ?? 0m,
            AvailablePoints = balance?.AvailablePoints ?? 0m,
            SeasonPoints = seasonPoints,
            ActiveSeasonId = activeSeason?.Id,
            ActiveSeasonName = activeSeason?.Name,
            CurrentSeasonRank = rank,
            TotalEarnedTransactionsCount = balance?.TotalEarnedTransactionsCount ?? 0,
            UpdatedAtUtc = balance?.UpdatedAtUtc,
        };
    }

    public Task<PagedResult<StudentPointsTransactionDto>> GetTransactionsAsync(
        Guid instituteId,
        PointsTransactionFilterDto filter,
        CancellationToken ct = default
    )
    {
        return _ledgerRepository.GetTransactionsPagedAsync(instituteId, filter, ct);
    }

    public async Task<PointsDashboardSummaryDto> GetDashboardSummaryAsync(
        Guid instituteId,
        CancellationToken ct = default
    )
    {
        var settings = await _settingsService.GetAsync(instituteId, ct);
        var activeSeason = await _seasonService.EnsureActiveSeasonAsync(instituteId, null, ct);

        var summary = await _ledgerRepository.GetDashboardSummaryAsync(
            instituteId,
            activeSeason?.Id,
            ct
        );

        summary.IsPointsSystemEnabled = settings.IsEnabled;
        summary.ActiveSeasonId = activeSeason?.Id;
        summary.ActiveSeasonName = activeSeason?.Name;
        summary.ActiveSeasonStartUtc = activeSeason?.StartDateUtc;
        summary.ActiveSeasonEndUtc = activeSeason?.EndDateUtc;

        return summary;
    }
}
