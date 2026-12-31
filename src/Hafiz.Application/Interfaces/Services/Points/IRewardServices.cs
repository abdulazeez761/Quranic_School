using System;
using System.Collections.Generic;
using System.IO;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.Common;
using Hafiz.Application.DTO.Points;

namespace Hafiz.Application.Interfaces.Services.Points;

public interface IRewardService
{
    Task<List<RewardDto>> GetInstituteRewardsAsync(
        Guid instituteId,
        bool activeOnly = false,
        CancellationToken ct = default
    );

    Task<RewardDto?> GetByIdAsync(Guid id, Guid instituteId, CancellationToken ct = default);

    Task<(bool Success, string Message, RewardDto? Reward)> CreateAsync(
        Guid instituteId,
        SaveRewardDto dto,
        Guid createdByUserId,
        CancellationToken ct = default
    );

    Task<(bool Success, string Message, RewardDto? Reward)> UpdateAsync(
        Guid instituteId,
        Guid rewardId,
        SaveRewardDto dto,
        Guid updatedByUserId,
        CancellationToken ct = default
    );

    Task<(bool Success, string Message, bool IsActive)> ToggleActiveAsync(
        Guid instituteId,
        Guid rewardId,
        Guid updatedByUserId,
        CancellationToken ct = default
    );

    Task<(bool Success, string Message)> DeleteAsync(
        Guid instituteId,
        Guid rewardId,
        Guid deletedByUserId,
        CancellationToken ct = default
    );
}

public interface IRewardRedemptionService
{
    Task<PagedResult<RewardRedemptionDto>> GetInstituteRedemptionsAsync(
        Guid instituteId,
        RedemptionFilterDto filter,
        CancellationToken ct = default
    );

    Task<PagedResult<RewardRedemptionDto>> GetStudentRedemptionsAsync(
        Guid instituteId,
        Guid studentId,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default
    );

    Task<(bool Success, string Message, Guid? RedemptionId)> RequestRedemptionAsync(
        Guid instituteId,
        Guid studentId,
        RequestRedemptionDto dto,
        CancellationToken ct = default
    );

    Task<(bool Success, string Message)> ApproveAsync(
        Guid instituteId,
        Guid redemptionId,
        Guid adminUserId,
        string? adminNotes = null,
        CancellationToken ct = default
    );

    Task<(bool Success, string Message)> MarkRedeemedAsync(
        Guid instituteId,
        Guid redemptionId,
        Guid adminUserId,
        string? adminNotes = null,
        CancellationToken ct = default
    );

    Task<(bool Success, string Message)> RejectAsync(
        Guid instituteId,
        Guid redemptionId,
        Guid adminUserId,
        string reason,
        CancellationToken ct = default
    );

    Task<(bool Success, string Message)> CancelByStudentAsync(
        Guid instituteId,
        Guid studentId,
        Guid redemptionId,
        CancellationToken ct = default
    );
}

public interface IRewardImageStorage
{
    Task<(bool Success, string? RelativeUrl, string? ErrorMessage)> SaveImageAsync(
        Guid instituteId,
        Stream content,
        string fileName,
        long lengthBytes,
        CancellationToken ct = default
    );

    void DeleteImageIfLocal(string? relativeUrl);
}
