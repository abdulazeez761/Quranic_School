using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Points;
using Hafiz.Application.Interfaces.Repositories;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Domain.Entities;

namespace Hafiz.Application.Services.Points;

public class RewardService : IRewardService
{
    private readonly IRewardRepository _rewardRepository;
    private readonly IPointsRealtimeNotifier _realtimeNotifier;

    public RewardService(
        IRewardRepository rewardRepository,
        IPointsRealtimeNotifier realtimeNotifier
    )
    {
        _rewardRepository = rewardRepository;
        _realtimeNotifier = realtimeNotifier;
    }

    public async Task<List<RewardDto>> GetInstituteRewardsAsync(
        Guid instituteId,
        bool activeOnly = false,
        CancellationToken ct = default
    )
    {
        var rewards = await _rewardRepository.GetByInstituteAsync(instituteId, activeOnly, ct);
        return rewards.Select(MapToDto).ToList();
    }

    public async Task<RewardDto?> GetByIdAsync(
        Guid id,
        Guid instituteId,
        CancellationToken ct = default
    )
    {
        var reward = await _rewardRepository.GetByIdAsync(id, instituteId, ct);
        return reward == null ? null : MapToDto(reward);
    }

    public async Task<(bool Success, string Message, RewardDto? Reward)> CreateAsync(
        Guid instituteId,
        SaveRewardDto dto,
        Guid createdByUserId,
        CancellationToken ct = default
    )
    {
        var validationError = Validate(dto);
        if (validationError != null)
            return (false, validationError, null);

        var reward = new Reward
        {
            Id = Guid.NewGuid(),
            InstituteId = instituteId,
            Name = dto.Name.Trim(),
            Description = dto.Description?.Trim(),
            ImageUrl = dto.ImageUrl?.Trim(),
            PointsCost = Math.Round(dto.PointsCost, 2, MidpointRounding.AwayFromZero),
            AvailableQuantity = dto.IsUnlimitedStock ? 0 : dto.AvailableQuantity,
            IsUnlimitedStock = dto.IsUnlimitedStock,
            IsActive = dto.IsActive,
            DisplayOrder = dto.DisplayOrder,
            CreatedAtUtc = DateTime.UtcNow,
            CreatedByUserId = createdByUserId,
            ConcurrencyStamp = Guid.NewGuid(),
        };

        await _rewardRepository.AddAsync(reward, ct);
        await _realtimeNotifier.PublishInstituteUpdateAsync(
            instituteId,
            new PointsRealtimeEvent(PointsRealtimeEventType.RewardChanged),
            ct
        );
        return (true, "تمت إضافة المكافأة بنجاح.", MapToDto(reward));
    }

    public async Task<(bool Success, string Message, RewardDto? Reward)> UpdateAsync(
        Guid instituteId,
        Guid rewardId,
        SaveRewardDto dto,
        Guid updatedByUserId,
        CancellationToken ct = default
    )
    {
        var validationError = Validate(dto);
        if (validationError != null)
            return (false, validationError, null);

        var existing = await _rewardRepository.GetByIdAsync(rewardId, instituteId, ct);
        if (existing == null)
            return (false, "المكافأة غير موجودة.", null);

        existing.Name = dto.Name.Trim();
        existing.Description = dto.Description?.Trim();
        if (!string.IsNullOrWhiteSpace(dto.ImageUrl))
            existing.ImageUrl = dto.ImageUrl.Trim();
        existing.PointsCost = Math.Round(dto.PointsCost, 2, MidpointRounding.AwayFromZero);
        existing.IsUnlimitedStock = dto.IsUnlimitedStock;
        existing.AvailableQuantity = dto.IsUnlimitedStock ? 0 : dto.AvailableQuantity;
        existing.IsActive = dto.IsActive;
        existing.DisplayOrder = dto.DisplayOrder;
        existing.UpdatedAtUtc = DateTime.UtcNow;
        existing.UpdatedByUserId = updatedByUserId;

        await _rewardRepository.UpdateAsync(existing, ct);
        await _realtimeNotifier.PublishInstituteUpdateAsync(
            instituteId,
            new PointsRealtimeEvent(PointsRealtimeEventType.RewardChanged),
            ct
        );
        return (true, "تم تحديث بيانات المكافأة بنجاح.", MapToDto(existing));
    }

    public async Task<(bool Success, string Message, bool IsActive)> ToggleActiveAsync(
        Guid instituteId,
        Guid rewardId,
        Guid updatedByUserId,
        CancellationToken ct = default
    )
    {
        var existing = await _rewardRepository.GetByIdAsync(rewardId, instituteId, ct);
        if (existing == null)
            return (false, "المكافأة غير موجودة.", false);

        existing.IsActive = !existing.IsActive;
        existing.UpdatedAtUtc = DateTime.UtcNow;
        existing.UpdatedByUserId = updatedByUserId;
        await _rewardRepository.UpdateAsync(existing, ct);
        await _realtimeNotifier.PublishInstituteUpdateAsync(
            instituteId,
            new PointsRealtimeEvent(PointsRealtimeEventType.RewardChanged),
            ct
        );

        return (
            true,
            existing.IsActive ? "تم تفعيل المكافأة بنجاح." : "تم إيقاف المكافأة بنجاح.",
            existing.IsActive
        );
    }

    public async Task<(bool Success, string Message)> DeleteAsync(
        Guid instituteId,
        Guid rewardId,
        Guid deletedByUserId,
        CancellationToken ct = default
    )
    {
        var deleted = await _rewardRepository.SoftDeleteAsync(
            rewardId,
            instituteId,
            deletedByUserId,
            ct
        );
        if (deleted)
        {
            await _realtimeNotifier.PublishInstituteUpdateAsync(
                instituteId,
                new PointsRealtimeEvent(PointsRealtimeEventType.RewardChanged),
                ct
            );
        }
        return deleted
            ? (true, "تم حذف المكافأة بنجاح مع الحفاظ على سجل طلبات الاستبدال السابقة.")
            : (false, "المكافأة غير موجودة.");
    }

    private static string? Validate(SaveRewardDto dto)
    {
        if (string.IsNullOrWhiteSpace(dto.Name) || dto.Name.Trim().Length < 2)
            return "اسم المكافأة مطلوب ولا يقل عن حرفين.";

        if (dto.PointsCost <= 0m)
            return "تكلفة المكافأة بالنقاط يجب أن تكون أكبر من صفر.";

        if (!dto.IsUnlimitedStock && dto.AvailableQuantity < 0)
            return "الكمية المتاحة لا يمكن أن تكون سالبة.";

        return null;
    }

    private static RewardDto MapToDto(Reward r) =>
        new()
        {
            Id = r.Id,
            InstituteId = r.InstituteId,
            Name = r.Name,
            Description = r.Description,
            ImageUrl = r.ImageUrl,
            PointsCost = r.PointsCost,
            AvailableQuantity = r.AvailableQuantity,
            TotalRedeemedCount = r.TotalRedeemedCount,
            IsUnlimitedStock = r.IsUnlimitedStock,
            IsActive = r.IsActive,
            DisplayOrder = r.DisplayOrder,
            CreatedAtUtc = r.CreatedAtUtc,
        };
}
