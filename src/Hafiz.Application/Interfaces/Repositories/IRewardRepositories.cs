using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.Common;
using Hafiz.Application.DTO.Points;
using Hafiz.Domain.Entities;

namespace Hafiz.Application.Interfaces.Repositories;

public interface IRewardRepository
{
    Task<Reward?> GetByIdAsync(Guid id, Guid instituteId, CancellationToken ct = default);
    Task<List<Reward>> GetByInstituteAsync(Guid instituteId, bool activeOnly = false, CancellationToken ct = default);
    Task AddAsync(Reward reward, CancellationToken ct = default);
    Task UpdateAsync(Reward reward, CancellationToken ct = default);
    Task<bool> SoftDeleteAsync(Guid id, Guid instituteId, Guid? deletedByUserId, CancellationToken ct = default);
}

public interface IRewardRedemptionRepository
{
    Task<RewardRedemption?> GetByIdAsync(Guid id, Guid instituteId, CancellationToken ct = default);

    Task<PagedResult<RewardRedemptionDto>> GetPagedAsync(
        Guid instituteId,
        RedemptionFilterDto filter,
        CancellationToken ct = default
    );

    /// <summary>
    /// Atomically verifies reward status, reserves stock, deducts available points,
    /// writes the immutable RedemptionHold ledger transaction, and records the Pending redemption.
    /// Safe against concurrent double-spend and overselling.
    /// </summary>
    Task<(bool Success, string Message, Guid? RedemptionId)> ReserveAndCreateRedemptionAsync(
        Guid instituteId,
        Guid studentId,
        Guid rewardId,
        int quantity,
        string? studentNotes,
        CancellationToken ct = default
    );

    Task<(bool Success, string Message)> ApproveRedemptionAsync(
        Guid instituteId,
        Guid redemptionId,
        Guid adminUserId,
        string? adminNotes,
        CancellationToken ct = default
    );

    Task<(bool Success, string Message)> MarkRedeemedAsync(
        Guid instituteId,
        Guid redemptionId,
        Guid adminUserId,
        string? adminNotes,
        CancellationToken ct = default
    );

    /// <summary>
    /// Atomically transitions a Pending/Approved request to Rejected (or Pending to Cancelled),
    /// restores reserved stock, refunds AvailablePoints, and posts an immutable RedemptionRefund transaction.
    /// Safe against concurrent double-refund.
    /// </summary>
    Task<(bool Success, string Message)> RejectOrCancelWithRefundAsync(
        Guid instituteId,
        Guid redemptionId,
        Guid actorUserId,
        bool isStudentCancel,
        string? reason,
        CancellationToken ct = default
    );
}
