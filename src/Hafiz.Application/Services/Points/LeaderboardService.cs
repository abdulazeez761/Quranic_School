using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Points;
using Hafiz.Application.Interfaces.Repositories;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Domain.Enums;
using Hafiz.Repositories.Interfaces;

namespace Hafiz.Application.Services.Points;

public class LeaderboardService : ILeaderboardService
{
    private readonly IPointsSeasonService _seasonService;
    private readonly IPointsSeasonRepository _seasonRepository;
    private readonly IPointsSettingsService _settingsService;
    private readonly IPointsSettingsRepository _settingsRepository;
    private readonly IPointsLedgerRepository _ledgerRepository;
    private readonly IStudentRepository _studentRepository;

    public LeaderboardService(
        IPointsSeasonService seasonService,
        IPointsSeasonRepository seasonRepository,
        IPointsSettingsService settingsService,
        IPointsSettingsRepository settingsRepository,
        IPointsLedgerRepository ledgerRepository,
        IStudentRepository studentRepository
    )
    {
        _seasonService = seasonService;
        _seasonRepository = seasonRepository;
        _settingsService = settingsService;
        _settingsRepository = settingsRepository;
        _ledgerRepository = ledgerRepository;
        _studentRepository = studentRepository;
    }

    public async Task<LeaderboardPageDto> GetInstituteLeaderboardAsync(
        Guid instituteId,
        Guid? seasonId = null,
        PointsActivityCategory? category = null,
        int page = 1,
        int pageSize = 20,
        Guid? currentStudentId = null,
        CancellationToken ct = default
    )
    {
        var settings = await _settingsService.GetAsync(instituteId, ct);
        if (!settings.LeaderboardEnabled)
        {
            return new LeaderboardPageDto { IsEnabled = false };
        }

        // Ensure there is always an active season before listing
        var activeSeason = await _seasonService.EnsureActiveSeasonAsync(instituteId, null, ct);
        var seasons = await _seasonRepository.GetInstituteSeasonsAsync(instituteId, ct);

        var selectedSeason =
            (seasonId.HasValue ? seasons.FirstOrDefault(s => s.Id == seasonId.Value) : null)
            ?? seasons.FirstOrDefault(s => s.Id == activeSeason.Id)
            ?? seasons.FirstOrDefault();

        if (selectedSeason == null)
        {
            return new LeaderboardPageDto
            {
                IsEnabled = true,
                AvailableSeasons = seasons,
                Page = page,
                PageSize = pageSize,
            };
        }

        var (entries, totalCount) = category.HasValue
            ? await _seasonRepository.GetCategoryLeaderboardPageAsync(
                instituteId,
                selectedSeason.Id,
                category.Value,
                page,
                pageSize,
                currentStudentId,
                ct
            )
            : await _seasonRepository.GetOverallLeaderboardPageAsync(
                instituteId,
                selectedSeason.Id,
                page,
                pageSize,
                currentStudentId,
                ct
            );

        LeaderboardEntryDto? currentStudentEntry = null;
        if (currentStudentId.HasValue)
        {
            currentStudentEntry = entries.FirstOrDefault(e => e.IsCurrentStudent);
            if (currentStudentEntry == null && !category.HasValue)
            {
                var standing = await _ledgerRepository.GetSeasonStandingAsync(
                    instituteId,
                    selectedSeason.Id,
                    currentStudentId.Value,
                    ct
                );
                if (standing != null)
                {
                    var rank = await _seasonRepository.GetStudentRankInSeasonAsync(
                        instituteId,
                        selectedSeason.Id,
                        currentStudentId.Value,
                        ct
                    );
                    var student = await _studentRepository.GetStudentBasicByIdAsync(
                        currentStudentId.Value,
                        instituteId
                    );
                    currentStudentEntry = new LeaderboardEntryDto
                    {
                        Rank = rank ?? 0,
                        StudentId = currentStudentId.Value,
                        DisplayName = student?.StudentInfo?.FullName ?? string.Empty,
                        SeasonPoints = standing.SeasonPoints,
                        EarnedTransactionsCount = standing.EarnedTransactionsCount,
                        AchievementsCount = standing.AchievementsCount,
                        LastActivityAtUtc = standing.LastActivityAtUtc,
                        IsCurrentStudent = true,
                    };
                }
            }
        }

        return new LeaderboardPageDto
        {
            IsEnabled = true,
            SelectedSeason = selectedSeason,
            AvailableSeasons = seasons,
            CategoryFilter = category,
            Entries = entries,
            CurrentStudentEntry = currentStudentEntry,
            TotalCount = totalCount,
            Page = Math.Max(1, page),
            PageSize = Math.Clamp(pageSize, 5, 100),
        };
    }

    public async Task<PublicLeaderboardDto?> GetPublicLeaderboardByTokenAsync(
        string token,
        CancellationToken ct = default
    )
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;

        var settingsEntity = await _settingsRepository.GetByPublicTokenAsync(token.Trim(), ct);
        if (settingsEntity == null)
            return null;

        var activeSeason = await _seasonService.EnsureActiveSeasonAsync(
            settingsEntity.InstituteId,
            null,
            ct
        );

        var rows = await _seasonRepository.GetPublicLeaderboardTopAsync(
            settingsEntity.InstituteId,
            activeSeason.Id,
            settingsEntity.Leaderboard.PublicTopCount,
            settingsEntity.Leaderboard.PublicDisplayNameMode,
            ct
        );

        return new PublicLeaderboardDto
        {
            InstituteName = settingsEntity.Institute?.Name ?? string.Empty,
            SeasonName = activeSeason.Name,
            SeasonStartDateUtc = activeSeason.StartDateUtc,
            SeasonEndDateUtc = activeSeason.EndDateUtc,
            ShowAchievements = settingsEntity.Leaderboard.ShowAchievementsOnPublic,
            GeneratedAtUtc = DateTime.UtcNow,
            Entries = rows,
        };
    }

    public async Task<Guid?> ResolvePublicInstituteIdByTokenAsync(
        string token,
        CancellationToken ct = default
    )
    {
        if (string.IsNullOrWhiteSpace(token))
            return null;

        var settingsEntity = await _settingsRepository.GetByPublicTokenAsync(token.Trim(), ct);
        return settingsEntity?.InstituteId;
    }
}
