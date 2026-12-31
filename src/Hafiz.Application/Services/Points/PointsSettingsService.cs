using System;
using System.Security.Cryptography;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Points;
using Hafiz.Application.Interfaces.Repositories;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;
using Microsoft.Extensions.Caching.Memory;

namespace Hafiz.Application.Services.Points;

public class PointsSettingsService : IPointsSettingsService
{
    private readonly IPointsSettingsRepository _repository;
    private readonly IMemoryCache _cache;
    private readonly IPointsRealtimeNotifier _realtimeNotifier;

    private static string CacheKey(Guid instituteId) => $"points-settings:{instituteId}";

    public PointsSettingsService(
        IPointsSettingsRepository repository,
        IMemoryCache cache,
        IPointsRealtimeNotifier realtimeNotifier
    )
    {
        _repository = repository;
        _cache = cache;
        _realtimeNotifier = realtimeNotifier;
    }

    public async Task<PointsSettingsSnapshot> GetAsync(
        Guid instituteId,
        CancellationToken ct = default
    )
    {
        var snapshot = await _cache.GetOrCreateAsync(
            CacheKey(instituteId),
            async entry =>
            {
                entry.AbsoluteExpirationRelativeToNow = TimeSpan.FromMinutes(20);
                entry.SlidingExpiration = TimeSpan.FromMinutes(10);

                var entity = await _repository.GetOrCreateByInstituteIdAsync(instituteId, ct);
                return MapToSnapshot(entity);
            }
        );

        return snapshot!;
    }

    public async Task<PointsSettingsSnapshot?> GetByPublicTokenAsync(
        string token,
        CancellationToken ct = default
    )
    {
        var entity = await _repository.GetByPublicTokenAsync(token, ct);
        return entity == null ? null : MapToSnapshot(entity);
    }

    public async Task UpdateEngineOptionsAsync(
        Guid instituteId,
        UpdatePointsEngineOptionsDto dto,
        Guid updatedByUserId,
        CancellationToken ct = default
    )
    {
        if (dto.RoundingDecimals < 0 || dto.RoundingDecimals > 2)
            throw new ArgumentOutOfRangeException(
                nameof(dto.RoundingDecimals),
                "عدد المنازل العشرية يجب أن يكون بين 0 و 2."
            );

        if (
            dto.ExpirationPolicy == PointsExpirationPolicy.ExpireAfterMonths
            && (!dto.ExpirationMonths.HasValue || dto.ExpirationMonths.Value < 1 || dto.ExpirationMonths.Value > 120)
        )
        {
            throw new ArgumentException(
                "يجب تحديد مدة انتهاء الصلاحية بالأشهر (من 1 إلى 120 شهراً) عند تفعيل سياسة انتهاء الصلاحية."
            );
        }

        var entity = await _repository.GetOrCreateByInstituteIdAsync(instituteId, ct);
        entity.Engine.IsEnabled = dto.IsEnabled;
        entity.Engine.AllowNegativeBalance = dto.AllowNegativeBalance;
        entity.Engine.ExpirationPolicy = dto.ExpirationPolicy;
        entity.Engine.ExpirationMonths =
            dto.ExpirationPolicy == PointsExpirationPolicy.ExpireAfterMonths
                ? dto.ExpirationMonths
                : null;
        entity.Engine.RoundingDecimals = dto.RoundingDecimals;
        entity.UpdatedAtUtc = DateTime.UtcNow;
        entity.UpdatedByUserId = updatedByUserId;

        await _repository.UpdateAsync(entity, ct);
        InvalidateCache(instituteId);
        await _realtimeNotifier.PublishInstituteUpdateAsync(
            instituteId,
            new PointsRealtimeEvent(PointsRealtimeEventType.SettingsChanged),
            ct
        );
    }

    public async Task UpdateSeasonOptionsAsync(
        Guid instituteId,
        UpdatePointsSeasonOptionsDto dto,
        Guid updatedByUserId,
        CancellationToken ct = default
    )
    {
        if (dto.DefaultDurationMonths < 1 || dto.DefaultDurationMonths > 24)
            throw new ArgumentOutOfRangeException(
                nameof(dto.DefaultDurationMonths),
                "مدة الموسم يجب أن تكون بين شهر واحد و 24 شهراً."
            );

        var entity = await _repository.GetOrCreateByInstituteIdAsync(instituteId, ct);
        entity.Season.DefaultDurationMonths = dto.DefaultDurationMonths;
        entity.Season.AutoCreateNextSeason = dto.AutoCreateNextSeason;
        entity.Season.SeasonNamePrefix = string.IsNullOrWhiteSpace(dto.SeasonNamePrefix)
            ? "الموسم"
            : dto.SeasonNamePrefix.Trim();
        entity.UpdatedAtUtc = DateTime.UtcNow;
        entity.UpdatedByUserId = updatedByUserId;

        await _repository.UpdateAsync(entity, ct);
        InvalidateCache(instituteId);
        await _realtimeNotifier.PublishInstituteUpdateAsync(
            instituteId,
            new PointsRealtimeEvent(PointsRealtimeEventType.SettingsChanged),
            ct
        );
    }

    public async Task UpdateLeaderboardOptionsAsync(
        Guid instituteId,
        UpdateLeaderboardOptionsDto dto,
        Guid updatedByUserId,
        CancellationToken ct = default
    )
    {
        var entity = await _repository.GetOrCreateByInstituteIdAsync(instituteId, ct);
        entity.Leaderboard.IsEnabled = dto.IsEnabled;
        entity.Leaderboard.PublicAccessEnabled = dto.PublicAccessEnabled;
        entity.Leaderboard.PublicDisplayNameMode = dto.PublicDisplayNameMode;
        entity.Leaderboard.PublicTopCount = Math.Clamp(dto.PublicTopCount, 5, 100);
        entity.Leaderboard.ShowAchievementsOnPublic = dto.ShowAchievementsOnPublic;

        // Auto-generate a secure token the first time public leaderboard is enabled
        if (
            dto.PublicAccessEnabled
            && string.IsNullOrWhiteSpace(entity.Leaderboard.PublicAccessToken)
        )
        {
            entity.Leaderboard.PublicAccessToken = GenerateSecureToken();
        }

        entity.UpdatedAtUtc = DateTime.UtcNow;
        entity.UpdatedByUserId = updatedByUserId;

        await _repository.UpdateAsync(entity, ct);
        InvalidateCache(instituteId);
        await _realtimeNotifier.PublishInstituteUpdateAsync(
            instituteId,
            new PointsRealtimeEvent(PointsRealtimeEventType.SettingsChanged),
            ct
        );
    }

    public async Task<string> RegeneratePublicTokenAsync(
        Guid instituteId,
        Guid updatedByUserId,
        CancellationToken ct = default
    )
    {
        var entity = await _repository.GetOrCreateByInstituteIdAsync(instituteId, ct);
        var token = GenerateSecureToken();
        entity.Leaderboard.PublicAccessToken = token;
        entity.UpdatedAtUtc = DateTime.UtcNow;
        entity.UpdatedByUserId = updatedByUserId;

        await _repository.UpdateAsync(entity, ct);
        InvalidateCache(instituteId);
        await _realtimeNotifier.PublishInstituteUpdateAsync(
            instituteId,
            new PointsRealtimeEvent(PointsRealtimeEventType.SettingsChanged),
            ct
        );
        return token;
    }

    public async Task EnsureInitializedAsync(Guid instituteId, CancellationToken ct = default)
    {
        await _repository.GetOrCreateByInstituteIdAsync(instituteId, ct);
    }

    public void InvalidateCache(Guid instituteId)
    {
        _cache.Remove(CacheKey(instituteId));
    }

    private static string GenerateSecureToken()
    {
        Span<byte> bytes = stackalloc byte[24];
        RandomNumberGenerator.Fill(bytes);
        return Convert.ToHexString(bytes).ToLowerInvariant();
    }

    private static PointsSettingsSnapshot MapToSnapshot(InstitutePointsSettings entity)
    {
        var engine = entity.Engine ?? new PointsEngineOptions();
        var season = entity.Season ?? new PointsSeasonOptions();
        var lb = entity.Leaderboard ?? new LeaderboardOptions();

        return new PointsSettingsSnapshot(
            entity.InstituteId,
            engine.IsEnabled,
            engine.AllowNegativeBalance,
            engine.ExpirationPolicy,
            engine.ExpirationMonths,
            engine.RoundingDecimals,
            season.DefaultDurationMonths,
            season.AutoCreateNextSeason,
            string.IsNullOrWhiteSpace(season.SeasonNamePrefix) ? "الموسم" : season.SeasonNamePrefix,
            lb.IsEnabled,
            lb.PublicAccessEnabled,
            lb.PublicAccessToken,
            lb.PublicDisplayNameMode,
            lb.PublicTopCount,
            lb.ShowAchievementsOnPublic,
            entity.UpdatedAtUtc
        );
    }
}
