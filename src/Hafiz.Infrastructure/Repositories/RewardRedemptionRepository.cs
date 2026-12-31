using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.Common;
using Hafiz.Application.DTO.Points;
using Hafiz.Application.Interfaces.Repositories;
using Hafiz.Data;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;

namespace Hafiz.Infrastructure.Repositories;

public class RewardRedemptionRepository : IRewardRedemptionRepository
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<RewardRedemptionRepository> _logger;

    public RewardRedemptionRepository(
        ApplicationDbContext context,
        ILogger<RewardRedemptionRepository> logger
    )
    {
        _context = context;
        _logger = logger;
    }

    private bool IsSqlite =>
        _context.Database.ProviderName?.Contains("Sqlite", StringComparison.OrdinalIgnoreCase)
        == true;

    public async Task<RewardRedemption?> GetByIdAsync(
        Guid id,
        Guid instituteId,
        CancellationToken ct = default
    )
    {
        return await _context
            .RewardRedemptions.AsNoTracking()
            .FirstOrDefaultAsync(r => r.Id == id && r.InstituteId == instituteId, ct);
    }

    public async Task<PagedResult<RewardRedemptionDto>> GetPagedAsync(
        Guid instituteId,
        RedemptionFilterDto filter,
        CancellationToken ct = default
    )
    {
        int page = Math.Max(1, filter.Page);
        int pageSize = Math.Clamp(filter.PageSize, 5, 100);

        var query = _context
            .RewardRedemptions.AsNoTracking()
            .Where(r => r.InstituteId == instituteId);

        if (filter.StudentId.HasValue)
            query = query.Where(r => r.StudentId == filter.StudentId.Value);

        if (filter.Status.HasValue)
            query = query.Where(r => r.Status == filter.Status.Value);

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(r => r.RequestedAtUtc)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(r => new RewardRedemptionDto
            {
                Id = r.Id,
                InstituteId = r.InstituteId,
                StudentId = r.StudentId,
                StudentName =
                    r.Student != null && r.Student.StudentInfo != null
                        ? (r.Student.StudentInfo.FirstName + " " + r.Student.StudentInfo.SecondName).Trim()
                        : string.Empty,
                RewardId = r.RewardId,
                RewardName = r.RewardNameSnapshot,
                RewardImageUrl = r.Reward != null ? r.Reward.ImageUrl : null,
                PointsCostSnapshot = r.PointsCostSnapshot,
                Quantity = r.Quantity,
                TotalPointsDeducted = r.TotalPointsDeducted,
                Status = r.Status,
                StudentNotes = r.StudentNotes,
                AdminNotes = r.AdminNotes,
                RejectionReason = r.RejectionReason,
                RequestedAtUtc = r.RequestedAtUtc,
                ReviewedAtUtc = r.ReviewedAtUtc,
                ReviewedByName =
                    r.ReviewedByUser != null
                        ? (r.ReviewedByUser.FirstName + " " + r.ReviewedByUser.SecondName).Trim()
                        : null,
                RedeemedAtUtc = r.RedeemedAtUtc,
                FulfilledByName =
                    r.FulfilledByUser != null
                        ? (r.FulfilledByUser.FirstName + " " + r.FulfilledByUser.SecondName).Trim()
                        : null,
                CancelledAtUtc = r.CancelledAtUtc,
            })
            .ToListAsync(ct);

        return new PagedResult<RewardRedemptionDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = pageSize,
        };
    }

    public async Task<(bool Success, string Message, Guid? RedemptionId)> ReserveAndCreateRedemptionAsync(
        Guid instituteId,
        Guid studentId,
        Guid rewardId,
        int quantity,
        string? studentNotes,
        CancellationToken ct = default
    )
    {
        if (quantity < 1)
            return (false, "الكمية المطلوبة غير صالحة.", null);

        var strategy = _context.Database.CreateExecutionStrategy();
        try
        {
            return await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();
                await using var tx = await _context.Database.BeginTransactionAsync(ct);

                var nowUtc = DateTime.UtcNow;

                var reward = await _context
                    .Rewards.AsNoTracking()
                    .FirstOrDefaultAsync(
                        r => r.Id == rewardId && r.InstituteId == instituteId && !r.IsDeleted,
                        ct
                    );

                if (reward == null || !reward.IsActive)
                {
                    await tx.RollbackAsync(ct);
                    return (false, "المكافأة غير متوفرة أو غير مفعّلة حالياً.", (Guid?)null);
                }

                decimal totalCost = reward.PointsCost * quantity;
                var newRewardStamp = Guid.NewGuid();

                // 1. Atomic conditional stock reservation (prevents concurrent overselling)
                int stockUpdated;
                if (reward.IsUnlimitedStock)
                {
                    stockUpdated = await _context
                        .Rewards.Where(r =>
                            r.Id == rewardId
                            && r.InstituteId == instituteId
                            && r.IsActive
                            && !r.IsDeleted
                        )
                        .ExecuteUpdateAsync(
                            s =>
                                s.SetProperty(
                                        r => r.TotalRedeemedCount,
                                        r => r.TotalRedeemedCount + quantity
                                    )
                                    .SetProperty(r => r.ConcurrencyStamp, newRewardStamp),
                            ct
                        );
                }
                else
                {
                    stockUpdated = await _context
                        .Rewards.Where(r =>
                            r.Id == rewardId
                            && r.InstituteId == instituteId
                            && r.IsActive
                            && !r.IsDeleted
                            && r.AvailableQuantity >= quantity
                        )
                        .ExecuteUpdateAsync(
                            s =>
                                s.SetProperty(
                                        r => r.AvailableQuantity,
                                        r => r.AvailableQuantity - quantity
                                    )
                                    .SetProperty(
                                        r => r.TotalRedeemedCount,
                                        r => r.TotalRedeemedCount + quantity
                                    )
                                    .SetProperty(r => r.ConcurrencyStamp, newRewardStamp),
                            ct
                        );
                }

                if (stockUpdated == 0)
                {
                    await tx.RollbackAsync(ct);
                    return (false, "الكمية المتاحة من هذه المكافأة غير كافية.", (Guid?)null);
                }

                // 2. Atomic conditional available-points deduction (prevents concurrent overspending)
                if (IsSqlite)
                {
                    // SQLite stores decimal as TEXT; verify numerically in C# under transaction + concurrency token
                    var balance = await _context.StudentPointsBalances.FirstOrDefaultAsync(
                        b => b.StudentId == studentId && b.InstituteId == instituteId,
                        ct
                    );

                    if (balance == null || balance.AvailablePoints < totalCost)
                    {
                        await tx.RollbackAsync(ct);
                        return (
                            false,
                            $"رصيد النقاط المتاح غير كافٍ. المطلوب: {totalCost:0.##} نقطة.",
                            (Guid?)null
                        );
                    }

                    balance.AvailablePoints -= totalCost;
                    balance.UpdatedAtUtc = nowUtc;
                    balance.ConcurrencyStamp = Guid.NewGuid();
                }
                else
                {
                    var newBalanceStamp = Guid.NewGuid();
                    int balanceUpdated = await _context
                        .StudentPointsBalances.Where(b =>
                            b.StudentId == studentId
                            && b.InstituteId == instituteId
                            && b.AvailablePoints >= totalCost
                        )
                        .ExecuteUpdateAsync(
                            s =>
                                s.SetProperty(
                                        b => b.AvailablePoints,
                                        b => b.AvailablePoints - totalCost
                                    )
                                    .SetProperty(b => b.UpdatedAtUtc, nowUtc)
                                    .SetProperty(b => b.ConcurrencyStamp, newBalanceStamp),
                            ct
                        );

                    if (balanceUpdated == 0)
                    {
                        await tx.RollbackAsync(ct);
                        return (
                            false,
                            $"رصيد النقاط المتاح غير كافٍ. المطلوب: {totalCost:0.##} نقطة.",
                            (Guid?)null
                        );
                    }
                }

                // 3. Create immutable RedemptionHold ledger entry (AvailableDelta ONLY; Lifetime & Season untouched!)
                var redemptionId = Guid.NewGuid();
                var holdTx = new StudentPointsTransaction
                {
                    Id = Guid.NewGuid(),
                    InstituteId = instituteId,
                    StudentId = studentId,
                    SeasonId = null,
                    Category = PointsActivityCategory.Reward,
                    ActivityType = PointsActivityType.RewardRedemption,
                    TransactionKind = PointsTransactionKind.RedemptionHold,
                    Points = -totalCost,
                    LifetimeDelta = 0m,
                    AvailableDelta = -totalCost,
                    SeasonDelta = 0m,
                    Description =
                        quantity > 1
                            ? $"حجز نقاط لاستبدال مكافأة: {reward.Name} (العدد: {quantity})"
                            : $"حجز نقاط لاستبدال مكافأة: {reward.Name}",
                    Reason = studentNotes?.Trim(),
                    SourceType = PointsSourceType.RewardRedemption,
                    SourceEntityId = redemptionId,
                    AppliedRuleNameSnapshot = reward.Name,
                    QuantitySnapshot = quantity,
                    UnitSnapshot = PointsCalculationUnit.Fixed,
                    IdempotencyKey = $"REDEEM_HOLD:{redemptionId:N}",
                    IsReversed = false,
                    OccurredAtUtc = nowUtc,
                    CreatedAtUtc = nowUtc,
                    PerformedByUserId = studentId,
                };

                var redemption = new RewardRedemption
                {
                    Id = redemptionId,
                    InstituteId = instituteId,
                    StudentId = studentId,
                    RewardId = reward.Id,
                    RewardNameSnapshot = reward.Name,
                    PointsCostSnapshot = reward.PointsCost,
                    Quantity = quantity,
                    TotalPointsDeducted = totalCost,
                    Status = RewardRedemptionStatus.Pending,
                    StudentNotes = studentNotes?.Trim(),
                    HoldTransactionId = holdTx.Id,
                    HoldTransaction = holdTx,
                    RequestedAtUtc = nowUtc,
                    ConcurrencyStamp = Guid.NewGuid(),
                };

                _context.StudentPointsTransactions.Add(holdTx);
                _context.RewardRedemptions.Add(redemption);

                await _context.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);

                return (true, "تم تقديم طلب استبدال المكافأة وحجز النقاط بنجاح.", redemption.Id);
            });
        }
        catch (DbUpdateConcurrencyException)
        {
            return (false, "حدث تعارض متزامن في الرصيد أو المخزون؛ يرجى المحاولة مرة أخرى.", null);
        }
        catch (Exception ex) when (IsSqliteLockContention(ex))
        {
            return (false, "النظام يعالج طلباً متزامناً حالياً؛ يرجى إعادة المحاولة.", null);
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed reserving reward {RewardId} for student {StudentId}",
                rewardId,
                studentId
            );
            return (false, "حدث خطأ غير متوقع أثناء تقديم طلب الاستبدال.", null);
        }
    }

    public async Task<(bool Success, string Message)> ApproveRedemptionAsync(
        Guid instituteId,
        Guid redemptionId,
        Guid adminUserId,
        string? adminNotes,
        CancellationToken ct = default
    )
    {
        var nowUtc = DateTime.UtcNow;
        var newStamp = Guid.NewGuid();
        var updated = await _context
            .RewardRedemptions.Where(r =>
                r.Id == redemptionId
                && r.InstituteId == instituteId
                && r.Status == RewardRedemptionStatus.Pending
            )
            .ExecuteUpdateAsync(
                s =>
                    s.SetProperty(r => r.Status, RewardRedemptionStatus.Approved)
                        .SetProperty(r => r.ReviewedAtUtc, nowUtc)
                        .SetProperty(r => r.ReviewedByUserId, adminUserId)
                        .SetProperty(r => r.AdminNotes, adminNotes)
                        .SetProperty(r => r.ConcurrencyStamp, newStamp),
                ct
            );

        return updated > 0
            ? (true, "تمت الموافقة على طلب الاستبدال بنجاح.")
            : (false, "تعذر الموافقة على الطلب؛ ربما تمت معالجته مسبقاً.");
    }

    public async Task<(bool Success, string Message)> MarkRedeemedAsync(
        Guid instituteId,
        Guid redemptionId,
        Guid adminUserId,
        string? adminNotes,
        CancellationToken ct = default
    )
    {
        var nowUtc = DateTime.UtcNow;
        var newStamp = Guid.NewGuid();
        var hasAdminNotes = !string.IsNullOrWhiteSpace(adminNotes);
        var updated = await _context
            .RewardRedemptions.Where(r =>
                r.Id == redemptionId
                && r.InstituteId == instituteId
                && (
                    r.Status == RewardRedemptionStatus.Pending
                    || r.Status == RewardRedemptionStatus.Approved
                )
            )
            .ExecuteUpdateAsync(
                s =>
                    s.SetProperty(r => r.Status, RewardRedemptionStatus.Redeemed)
                        .SetProperty(r => r.RedeemedAtUtc, nowUtc)
                        .SetProperty(r => r.FulfilledByUserId, adminUserId)
                        .SetProperty(r => r.ReviewedAtUtc, r => r.ReviewedAtUtc ?? nowUtc)
                        .SetProperty(r => r.ReviewedByUserId, r => r.ReviewedByUserId ?? adminUserId)
                        .SetProperty(
                            r => r.AdminNotes,
                            r => hasAdminNotes ? adminNotes : r.AdminNotes
                        )
                        .SetProperty(r => r.ConcurrencyStamp, newStamp),
                ct
            );

        return updated > 0
            ? (true, "تم تسليم المكافأة وإغلاق الطلب بنجاح.")
            : (false, "تعذر إكمال التسليم؛ ربما تم تغيير حالة الطلب مسبقاً.");
    }

    public async Task<(bool Success, string Message)> RejectOrCancelWithRefundAsync(
        Guid instituteId,
        Guid redemptionId,
        Guid actorUserId,
        bool isStudentCancel,
        string? reason,
        CancellationToken ct = default
    )
    {
        var strategy = _context.Database.CreateExecutionStrategy();
        try
        {
            return await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();
                await using var tx = await _context.Database.BeginTransactionAsync(ct);

                var nowUtc = DateTime.UtcNow;
                var targetStatus = isStudentCancel
                    ? RewardRedemptionStatus.Cancelled
                    : RewardRedemptionStatus.Rejected;

                var redemption = await _context
                    .RewardRedemptions.AsNoTracking()
                    .FirstOrDefaultAsync(
                        r => r.Id == redemptionId && r.InstituteId == instituteId,
                        ct
                    );

                if (redemption == null)
                {
                    await tx.RollbackAsync(ct);
                    return (false, "طلب الاستبدال غير موجود.");
                }

                if (isStudentCancel && redemption.StudentId != actorUserId)
                {
                    await tx.RollbackAsync(ct);
                    return (false, "غير مصرح لك بإلغاء هذا الطلب.");
                }

                // Atomic guarded status transition prevents double-refund under concurrent clicks
                var guardedQuery = _context.RewardRedemptions.Where(r =>
                    r.Id == redemptionId && r.InstituteId == instituteId
                );

                guardedQuery = isStudentCancel
                    ? guardedQuery.Where(r =>
                        r.StudentId == actorUserId && r.Status == RewardRedemptionStatus.Pending
                    )
                    : guardedQuery.Where(r =>
                        r.Status == RewardRedemptionStatus.Pending
                        || r.Status == RewardRedemptionStatus.Approved
                    );

                var newRedemptionStamp = Guid.NewGuid();
                string? rejectionReasonToSet = isStudentCancel ? null : reason;
                DateTime? reviewedAtToSet = isStudentCancel ? redemption.ReviewedAtUtc : nowUtc;
                Guid? reviewedByToSet = isStudentCancel ? redemption.ReviewedByUserId : actorUserId;
                DateTime? cancelledAtToSet = isStudentCancel ? nowUtc : redemption.CancelledAtUtc;

                int transitioned = await guardedQuery.ExecuteUpdateAsync(
                    s =>
                        s.SetProperty(r => r.Status, targetStatus)
                            .SetProperty(r => r.RejectionReason, rejectionReasonToSet)
                            .SetProperty(r => r.ReviewedAtUtc, reviewedAtToSet)
                            .SetProperty(r => r.ReviewedByUserId, reviewedByToSet)
                            .SetProperty(r => r.CancelledAtUtc, cancelledAtToSet)
                            .SetProperty(r => r.ConcurrencyStamp, newRedemptionStamp),
                    ct
                );

                if (transitioned == 0)
                {
                    await tx.RollbackAsync(ct);
                    return (
                        false,
                        isStudentCancel
                            ? "لا يمكن إلغاء هذا الطلب بعد معالجته."
                            : "تعذر رفض الطلب؛ ربما تمت معالجته مسبقاً."
                    );
                }

                // 1. Restore reward stock (ignore soft-delete filter in case reward was archived while request pending)
                var newRewardStamp = Guid.NewGuid();
                await _context
                    .Rewards.IgnoreQueryFilters()
                    .Where(r => r.Id == redemption.RewardId && r.InstituteId == instituteId)
                    .ExecuteUpdateAsync(
                        s =>
                            s.SetProperty(
                                    r => r.AvailableQuantity,
                                    r =>
                                        r.IsUnlimitedStock
                                            ? r.AvailableQuantity
                                            : r.AvailableQuantity + redemption.Quantity
                                )
                                .SetProperty(
                                    r => r.TotalRedeemedCount,
                                    r =>
                                        r.TotalRedeemedCount >= redemption.Quantity
                                            ? r.TotalRedeemedCount - redemption.Quantity
                                            : 0
                                )
                                .SetProperty(r => r.ConcurrencyStamp, newRewardStamp),
                        ct
                    );

                // 2. Post immutable RedemptionRefund ledger transaction
                var refundTx = new StudentPointsTransaction
                {
                    Id = Guid.NewGuid(),
                    InstituteId = instituteId,
                    StudentId = redemption.StudentId,
                    SeasonId = null,
                    Category = PointsActivityCategory.Reward,
                    ActivityType = PointsActivityType.RewardRedemption,
                    TransactionKind = PointsTransactionKind.RedemptionRefund,
                    Points = redemption.TotalPointsDeducted,
                    LifetimeDelta = 0m,
                    AvailableDelta = redemption.TotalPointsDeducted,
                    SeasonDelta = 0m,
                    Description = isStudentCancel
                        ? $"استرداد نقاط بعد إلغاء طلب المكافأة: {redemption.RewardNameSnapshot}"
                        : $"استرداد نقاط بعد رفض طلب المكافأة: {redemption.RewardNameSnapshot}",
                    Reason = reason,
                    SourceType = PointsSourceType.RewardRedemption,
                    SourceEntityId = redemption.Id,
                    AppliedRuleNameSnapshot = redemption.RewardNameSnapshot,
                    QuantitySnapshot = redemption.Quantity,
                    UnitSnapshot = PointsCalculationUnit.Fixed,
                    IdempotencyKey = $"REDEEM_REFUND:{redemption.Id:N}",
                    IsReversed = false,
                    ReversedTransactionId = redemption.HoldTransactionId,
                    OccurredAtUtc = nowUtc,
                    CreatedAtUtc = nowUtc,
                    PerformedByUserId = actorUserId,
                };

                _context.StudentPointsTransactions.Add(refundTx);

                // 3. Restore student's available balance atomically
                if (IsSqlite)
                {
                    var balance = await _context.StudentPointsBalances.FirstAsync(
                        b => b.StudentId == redemption.StudentId && b.InstituteId == instituteId,
                        ct
                    );
                    balance.AvailablePoints += redemption.TotalPointsDeducted;
                    balance.UpdatedAtUtc = nowUtc;
                    balance.ConcurrencyStamp = Guid.NewGuid();
                }
                else
                {
                    var newBalanceStamp = Guid.NewGuid();
                    await _context
                        .StudentPointsBalances.Where(b =>
                            b.StudentId == redemption.StudentId && b.InstituteId == instituteId
                        )
                        .ExecuteUpdateAsync(
                            s =>
                                s.SetProperty(
                                        b => b.AvailablePoints,
                                        b => b.AvailablePoints + redemption.TotalPointsDeducted
                                    )
                                    .SetProperty(b => b.UpdatedAtUtc, nowUtc)
                                    .SetProperty(b => b.ConcurrencyStamp, newBalanceStamp),
                            ct
                        );
                }

                await _context.SaveChangesAsync(ct);

                // Link RefundTransactionId back to the redemption row
                await _context
                    .RewardRedemptions.Where(r => r.Id == redemption.Id)
                    .ExecuteUpdateAsync(
                        s => s.SetProperty(r => r.RefundTransactionId, refundTx.Id),
                        ct
                    );

                await tx.CommitAsync(ct);

                return (
                    true,
                    isStudentCancel
                        ? "تم إلغاء الطلب وإعادة النقاط المتاحة إلى رصيدك بنجاح."
                        : "تم رفض الطلب وإعادة النقاط والمخزون المحجوز بنجاح."
                );
            });
        }
        catch (Exception ex)
        {
            _logger.LogError(
                ex,
                "Failed rejecting/cancelling redemption {RedemptionId}",
                redemptionId
            );
            return (false, "حدث خطأ غير متوقع أثناء معالجة الاسترداد.");
        }
    }

    private static bool IsSqliteLockContention(Exception ex)
    {
        var msg = ex.InnerException?.Message ?? ex.Message;
        return msg.Contains("database is locked", StringComparison.OrdinalIgnoreCase)
            || msg.Contains("SQLITE_BUSY", StringComparison.OrdinalIgnoreCase);
    }
}
