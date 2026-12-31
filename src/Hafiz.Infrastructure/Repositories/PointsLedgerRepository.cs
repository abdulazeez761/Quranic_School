using System;
using System.Collections.Generic;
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

public class PointsLedgerRepository : IPointsLedgerRepository
{
    private readonly ApplicationDbContext _context;
    private readonly ILogger<PointsLedgerRepository> _logger;

    public PointsLedgerRepository(
        ApplicationDbContext context,
        ILogger<PointsLedgerRepository> logger
    )
    {
        _context = context;
        _logger = logger;
    }

    public async Task<List<StudentPointsTransaction>> GetActiveSourceTransactionsAsync(
        Guid instituteId,
        PointsSourceType sourceType,
        Guid sourceEntityId,
        CancellationToken ct = default
    )
    {
        return await _context
            .StudentPointsTransactions.AsNoTracking()
            .Where(t =>
                t.InstituteId == instituteId
                && t.SourceType == sourceType
                && t.SourceEntityId == sourceEntityId
                && !t.IsReversed
                && (
                    t.TransactionKind == PointsTransactionKind.ActivityAward
                    || t.TransactionKind == PointsTransactionKind.ActivityDeduction
                )
            )
            .OrderBy(t => t.CreatedAtUtc)
            .ToListAsync(ct);
    }

    public async Task<decimal> GetDailyAwardedPointsForRuleAsync(
        Guid instituteId,
        Guid studentId,
        Guid ruleId,
        DateTime utcDayStart,
        DateTime utcDayEndExclusive,
        Guid? excludeSourceEntityId = null,
        CancellationToken ct = default
    )
    {
        var query = _context
            .StudentPointsTransactions.AsNoTracking()
            .Where(t =>
                t.InstituteId == instituteId
                && t.StudentId == studentId
                && t.AppliedRuleId == ruleId
                && !t.IsReversed
                && t.TransactionKind == PointsTransactionKind.ActivityAward
                && t.OccurredAtUtc >= utcDayStart
                && t.OccurredAtUtc < utcDayEndExclusive
            );

        if (excludeSourceEntityId.HasValue)
            query = query.Where(t => t.SourceEntityId != excludeSourceEntityId.Value);

        var values = await query.Select(t => t.Points).ToListAsync(ct);
        return values.Sum();
    }

    public async Task<StudentPointsBalance?> GetBalanceAsync(
        Guid instituteId,
        Guid studentId,
        CancellationToken ct = default
    )
    {
        return await _context
            .StudentPointsBalances.AsNoTracking()
            .FirstOrDefaultAsync(
                b => b.InstituteId == instituteId && b.StudentId == studentId,
                ct
            );
    }

    public async Task<StudentSeasonPoints?> GetSeasonStandingAsync(
        Guid instituteId,
        Guid seasonId,
        Guid studentId,
        CancellationToken ct = default
    )
    {
        return await _context
            .StudentSeasonPoints.AsNoTracking()
            .FirstOrDefaultAsync(
                sp =>
                    sp.InstituteId == instituteId
                    && sp.SeasonId == seasonId
                    && sp.StudentId == studentId,
                ct
            );
    }

    public async Task<LedgerCommitResult> CommitReconciliationAsync(
        LedgerReconciliationCommand command,
        CancellationToken ct = default
    )
    {
        if (command.TransactionIdsToReverse.Count == 0 && command.NewEntries.Count == 0)
            return new LedgerCommitResult(true, "لا توجد حركات نقاط مطلوبة.", WasIdempotentSkip: true);

        var strategy = _context.Database.CreateExecutionStrategy();
        try
        {
            return await strategy.ExecuteAsync(async () =>
            {
                _context.ChangeTracker.Clear();
                await using var tx = await _context.Database.BeginTransactionAsync(ct);

                var nowUtc = DateTime.UtcNow;

                // Idempotency fast-check for proposed keys
                if (command.NewEntries.Count > 0)
                {
                    var proposedKeys = command.NewEntries.Select(e => e.IdempotencyKey).ToList();
                    var existingKeys = await _context
                        .StudentPointsTransactions.AsNoTracking()
                        .Where(t => proposedKeys.Contains(t.IdempotencyKey))
                        .Select(t => t.IdempotencyKey)
                        .ToListAsync(ct);

                    if (
                        existingKeys.Count == proposedKeys.Count
                        && command.TransactionIdsToReverse.Count == 0
                    )
                    {
                        await tx.RollbackAsync(ct);
                        return new LedgerCommitResult(
                            true,
                            "تمت معالجة هذا النشاط مسبقاً.",
                            WasIdempotentSkip: true
                        );
                    }
                }

                var balance = await EnsureBalanceTrackedAsync(
                    command.InstituteId,
                    command.StudentId,
                    nowUtc,
                    ct
                );

                var seasonStandings = new Dictionary<Guid, StudentSeasonPoints>();
                decimal lifetimeDeltaTotal = 0m;
                decimal availableDeltaTotal = 0m;
                int earnedCountDeltaTotal = 0;
                int reversedCount = 0;
                int createdCount = 0;
                Guid? firstCreatedId = null;

                // 1. Reverse superseded active transactions (immutably)
                if (command.TransactionIdsToReverse.Count > 0)
                {
                    var toReverse = await _context
                        .StudentPointsTransactions.Where(t =>
                            command.TransactionIdsToReverse.Contains(t.Id)
                            && t.InstituteId == command.InstituteId
                            && t.StudentId == command.StudentId
                            && !t.IsReversed
                        )
                        .ToListAsync(ct);

                    foreach (var orig in toReverse)
                    {
                        orig.IsReversed = true;

                        var reversal = new StudentPointsTransaction
                        {
                            Id = Guid.NewGuid(),
                            InstituteId = orig.InstituteId,
                            StudentId = orig.StudentId,
                            SeasonId = orig.SeasonId,
                            Category = orig.Category,
                            ActivityType = orig.ActivityType,
                            TransactionKind = PointsTransactionKind.Reversal,
                            Points = -orig.Points,
                            LifetimeDelta = -orig.LifetimeDelta,
                            AvailableDelta = -orig.AvailableDelta,
                            SeasonDelta = -orig.SeasonDelta,
                            Description = $"عكس قيد سابق: {orig.Description}",
                            Reason = command.ReversalReason ?? "تحديث أو حذف النشاط المصدر",
                            SourceType = orig.SourceType,
                            SourceEntityId = orig.SourceEntityId,
                            SourceStateSignature = command.SourceStateSignature,
                            AppliedRuleId = orig.AppliedRuleId,
                            AppliedRuleNameSnapshot = orig.AppliedRuleNameSnapshot,
                            QuantitySnapshot = orig.QuantitySnapshot,
                            UnitSnapshot = orig.UnitSnapshot,
                            IdempotencyKey = $"REV:{orig.Id:N}",
                            IsReversed = false,
                            ReversedTransactionId = orig.Id,
                            OccurredAtUtc = nowUtc,
                            CreatedAtUtc = nowUtc,
                            PerformedByUserId = command.PerformedByUserId,
                        };

                        _context.StudentPointsTransactions.Add(reversal);
                        reversedCount++;

                        lifetimeDeltaTotal += reversal.LifetimeDelta;
                        availableDeltaTotal += reversal.AvailableDelta;
                        if (orig.TransactionKind == PointsTransactionKind.ActivityAward && orig.Points > 0)
                            earnedCountDeltaTotal--;

                        if (orig.SeasonId.HasValue && reversal.SeasonDelta != 0)
                        {
                            var standing = await GetOrEnsureSeasonStandingTrackedAsync(
                                seasonStandings,
                                orig.InstituteId,
                                orig.SeasonId.Value,
                                orig.StudentId,
                                nowUtc,
                                ct
                            );
                            standing.SeasonPoints += reversal.SeasonDelta;
                            if (orig.TransactionKind == PointsTransactionKind.ActivityAward && orig.Points > 0)
                            {
                                standing.EarnedTransactionsCount = Math.Max(
                                    0,
                                    standing.EarnedTransactionsCount - 1
                                );
                            }
                            if (IsAchievementActivity(orig.ActivityType) && orig.Points > 0)
                            {
                                standing.AchievementsCount = Math.Max(
                                    0,
                                    standing.AchievementsCount - 1
                                );
                            }
                            standing.ConcurrencyStamp = Guid.NewGuid();
                        }
                    }
                }

                // 2. Insert new immutable ledger entries with non-negative balance protection
                decimal runningAvailable = balance.AvailablePoints + availableDeltaTotal;
                StudentSeasonPoints? activeSeasonStanding = null;
                if (command.SeasonId.HasValue && command.NewEntries.Count > 0)
                {
                    activeSeasonStanding = await GetOrEnsureSeasonStandingTrackedAsync(
                        seasonStandings,
                        command.InstituteId,
                        command.SeasonId.Value,
                        command.StudentId,
                        nowUtc,
                        ct
                    );
                }

                foreach (var entry in command.NewEntries)
                {
                    decimal appliedPoints = entry.Points;
                    decimal appliedLifetime = entry.LifetimeDelta;
                    decimal appliedAvailable = entry.AvailableDelta;
                    decimal appliedSeason = command.SeasonId.HasValue ? entry.SeasonDelta : 0m;
                    string? effectiveReason = entry.Reason;

                    // Enforce non-negative available balance policy while preserving exact ledger SUM invariant
                    if (!command.AllowNegativeBalance && appliedAvailable < 0m)
                    {
                        decimal floorAvailable = Math.Max(0m, runningAvailable);
                        if (runningAvailable + appliedAvailable < 0m)
                        {
                            decimal cappedDeduction = -floorAvailable;
                            effectiveReason = string.IsNullOrWhiteSpace(effectiveReason)
                                ? $"تطبيق سياسة عدم السماح بالرصيد السالب (الخصم الأصلي: {appliedAvailable:0.##})"
                                : $"{effectiveReason} — تطبيق سياسة عدم السماح بالرصيد السالب (الخصم الأصلي: {appliedAvailable:0.##})";
                            appliedAvailable = cappedDeduction;
                            appliedPoints = cappedDeduction;
                        }
                    }

                    if (!command.AllowNegativeBalance && activeSeasonStanding != null && appliedSeason < 0m)
                    {
                        decimal floorSeason = Math.Max(0m, activeSeasonStanding.SeasonPoints);
                        if (activeSeasonStanding.SeasonPoints + appliedSeason < 0m)
                        {
                            appliedSeason = -floorSeason;
                        }
                    }

                    var entity = new StudentPointsTransaction
                    {
                        Id = Guid.NewGuid(),
                        InstituteId = command.InstituteId,
                        StudentId = command.StudentId,
                        SeasonId = command.SeasonId,
                        Category = entry.Category,
                        ActivityType = entry.ActivityType,
                        TransactionKind = entry.TransactionKind,
                        Points = appliedPoints,
                        LifetimeDelta = appliedLifetime,
                        AvailableDelta = appliedAvailable,
                        SeasonDelta = appliedSeason,
                        Description = entry.Description,
                        Reason = effectiveReason,
                        SourceType = command.SourceType,
                        SourceEntityId = command.SourceEntityId,
                        SourceStateSignature = command.SourceStateSignature,
                        AppliedRuleId = entry.AppliedRuleId,
                        AppliedRuleNameSnapshot = entry.AppliedRuleNameSnapshot,
                        QuantitySnapshot = entry.QuantitySnapshot,
                        UnitSnapshot = entry.UnitSnapshot,
                        IdempotencyKey = entry.IdempotencyKey,
                        IsReversed = false,
                        OccurredAtUtc = command.OccurredAtUtc,
                        CreatedAtUtc = nowUtc,
                        PerformedByUserId = command.PerformedByUserId,
                    };

                    _context.StudentPointsTransactions.Add(entity);
                    firstCreatedId ??= entity.Id;
                    createdCount++;

                    lifetimeDeltaTotal += appliedLifetime;
                    availableDeltaTotal += appliedAvailable;
                    runningAvailable += appliedAvailable;

                    if (entry.TransactionKind == PointsTransactionKind.ActivityAward && appliedPoints > 0)
                        earnedCountDeltaTotal++;

                    if (activeSeasonStanding != null)
                    {
                        activeSeasonStanding.SeasonPoints += appliedSeason;
                        if (entry.TransactionKind == PointsTransactionKind.ActivityAward && appliedPoints > 0)
                            activeSeasonStanding.EarnedTransactionsCount++;
                        if (entry.CountsAsAchievement && appliedPoints > 0)
                            activeSeasonStanding.AchievementsCount++;
                        activeSeasonStanding.LastActivityAtUtc = nowUtc;
                        activeSeasonStanding.ConcurrencyStamp = Guid.NewGuid();
                    }
                }

                // 3. Apply projected balance updates atomically
                balance.LifetimePoints += lifetimeDeltaTotal;
                balance.AvailablePoints += availableDeltaTotal;
                balance.TotalEarnedTransactionsCount = Math.Max(
                    0,
                    balance.TotalEarnedTransactionsCount + earnedCountDeltaTotal
                );
                balance.UpdatedAtUtc = nowUtc;
                balance.ConcurrencyStamp = Guid.NewGuid();

                await _context.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);

                return new LedgerCommitResult(
                    true,
                    "تم تسجيل حركة النقاط بنجاح.",
                    WasIdempotentSkip: false,
                    TransactionsCreated: createdCount,
                    TransactionsReversed: reversedCount,
                    NetAvailableDelta: availableDeltaTotal,
                    PrimaryTransactionId: firstCreatedId
                );
            });
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            _logger.LogInformation(
                "Duplicate points ledger write prevented by DB constraint for Student {StudentId}, Source {SourceType}:{SourceEntityId}",
                command.StudentId,
                command.SourceType,
                command.SourceEntityId
            );
            return new LedgerCommitResult(
                true,
                "تم منع تكرار منح النقاط تلقائياً.",
                WasIdempotentSkip: true
            );
        }
    }

    public async Task<LedgerCommitResult> CommitStandaloneTransactionAsync(
        StandaloneLedgerCommand command,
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

                bool keyExists = await _context
                    .StudentPointsTransactions.AsNoTracking()
                    .AnyAsync(t => t.IdempotencyKey == command.Entry.IdempotencyKey, ct);

                if (keyExists)
                {
                    await tx.RollbackAsync(ct);
                    return new LedgerCommitResult(
                        true,
                        "تمت معالجة هذه العملية مسبقاً.",
                        WasIdempotentSkip: true
                    );
                }

                var balance = await EnsureBalanceTrackedAsync(
                    command.InstituteId,
                    command.StudentId,
                    nowUtc,
                    ct
                );

                // For manual debits, strictly reject if negative balance is disallowed
                if (
                    !command.AllowNegativeBalance
                    && command.Entry.AvailableDelta < 0m
                    && balance.AvailablePoints + command.Entry.AvailableDelta < 0m
                )
                {
                    await tx.RollbackAsync(ct);
                    return new LedgerCommitResult(
                        false,
                        $"رصيد الطالب المتاح ({balance.AvailablePoints:0.##}) غير كافٍ لإتمام الخصم المطلوب ({Math.Abs(command.Entry.AvailableDelta):0.##})."
                    );
                }

                decimal effectiveSeasonDelta = command.SeasonId.HasValue
                    ? command.Entry.SeasonDelta
                    : 0m;

                StudentSeasonPoints? seasonStanding = null;
                if (command.SeasonId.HasValue && effectiveSeasonDelta != 0m)
                {
                    seasonStanding = await _context.StudentSeasonPoints.FirstOrDefaultAsync(
                        sp =>
                            sp.InstituteId == command.InstituteId
                            && sp.SeasonId == command.SeasonId.Value
                            && sp.StudentId == command.StudentId,
                        ct
                    );

                    if (seasonStanding == null)
                    {
                        seasonStanding = new StudentSeasonPoints
                        {
                            Id = Guid.NewGuid(),
                            InstituteId = command.InstituteId,
                            SeasonId = command.SeasonId.Value,
                            StudentId = command.StudentId,
                            SeasonPoints = 0m,
                            EarnedTransactionsCount = 0,
                            AchievementsCount = 0,
                            LastActivityAtUtc = nowUtc,
                            ConcurrencyStamp = Guid.NewGuid(),
                        };
                        _context.StudentSeasonPoints.Add(seasonStanding);
                    }

                    if (
                        !command.AllowNegativeBalance
                        && effectiveSeasonDelta < 0m
                        && seasonStanding.SeasonPoints + effectiveSeasonDelta < 0m
                    )
                    {
                        effectiveSeasonDelta = -Math.Max(0m, seasonStanding.SeasonPoints);
                    }
                }

                var txEntity = new StudentPointsTransaction
                {
                    Id = Guid.NewGuid(),
                    InstituteId = command.InstituteId,
                    StudentId = command.StudentId,
                    SeasonId = command.SeasonId,
                    Category = command.Entry.Category,
                    ActivityType = command.Entry.ActivityType,
                    TransactionKind = command.Entry.TransactionKind,
                    Points = command.Entry.Points,
                    LifetimeDelta = command.Entry.LifetimeDelta,
                    AvailableDelta = command.Entry.AvailableDelta,
                    SeasonDelta = effectiveSeasonDelta,
                    Description = command.Entry.Description,
                    Reason = command.Entry.Reason,
                    SourceType = command.SourceType,
                    SourceEntityId = command.SourceEntityId,
                    AppliedRuleId = command.Entry.AppliedRuleId,
                    AppliedRuleNameSnapshot = command.Entry.AppliedRuleNameSnapshot,
                    QuantitySnapshot = command.Entry.QuantitySnapshot,
                    UnitSnapshot = command.Entry.UnitSnapshot,
                    IdempotencyKey = command.Entry.IdempotencyKey,
                    IsReversed = false,
                    OccurredAtUtc = command.OccurredAtUtc,
                    CreatedAtUtc = nowUtc,
                    PerformedByUserId = command.PerformedByUserId,
                };

                _context.StudentPointsTransactions.Add(txEntity);

                balance.LifetimePoints += txEntity.LifetimeDelta;
                balance.AvailablePoints += txEntity.AvailableDelta;
                if (
                    (
                        txEntity.TransactionKind == PointsTransactionKind.ManualCredit
                        || txEntity.TransactionKind == PointsTransactionKind.ActivityAward
                    )
                    && txEntity.Points > 0
                )
                {
                    balance.TotalEarnedTransactionsCount++;
                }
                balance.UpdatedAtUtc = nowUtc;
                balance.ConcurrencyStamp = Guid.NewGuid();

                if (seasonStanding != null)
                {
                    seasonStanding.SeasonPoints += effectiveSeasonDelta;
                    if (txEntity.Points > 0)
                        seasonStanding.EarnedTransactionsCount++;
                    if (command.Entry.CountsAsAchievement && txEntity.Points > 0)
                        seasonStanding.AchievementsCount++;
                    seasonStanding.LastActivityAtUtc = nowUtc;
                    seasonStanding.ConcurrencyStamp = Guid.NewGuid();
                }

                await _context.SaveChangesAsync(ct);
                await tx.CommitAsync(ct);

                return new LedgerCommitResult(
                    true,
                    "تم تسجيل الحركة في سجل النقاط بنجاح.",
                    WasIdempotentSkip: false,
                    TransactionsCreated: 1,
                    NetAvailableDelta: txEntity.AvailableDelta,
                    PrimaryTransactionId: txEntity.Id
                );
            });
        }
        catch (DbUpdateException ex) when (IsUniqueConstraintViolation(ex))
        {
            return new LedgerCommitResult(
                true,
                "تمت معالجة هذه العملية مسبقاً.",
                WasIdempotentSkip: true
            );
        }
    }

    public async Task<PagedResult<StudentPointsTransactionDto>> GetTransactionsPagedAsync(
        Guid instituteId,
        PointsTransactionFilterDto filter,
        CancellationToken ct = default
    )
    {
        int page = Math.Max(1, filter.Page);
        int pageSize = Math.Clamp(filter.PageSize, 5, 100);

        var query = _context
            .StudentPointsTransactions.AsNoTracking()
            .Where(t => t.InstituteId == instituteId);

        if (filter.StudentId.HasValue)
            query = query.Where(t => t.StudentId == filter.StudentId.Value);

        if (filter.SeasonId.HasValue)
            query = query.Where(t => t.SeasonId == filter.SeasonId.Value);

        if (filter.Category.HasValue)
            query = query.Where(t => t.Category == filter.Category.Value);

        if (filter.Kind.HasValue)
            query = query.Where(t => t.TransactionKind == filter.Kind.Value);

        if (filter.FromUtc.HasValue)
            query = query.Where(t => t.OccurredAtUtc >= filter.FromUtc.Value);

        if (filter.ToUtc.HasValue)
            query = query.Where(t => t.OccurredAtUtc <= filter.ToUtc.Value);

        if (!filter.IncludeReversed)
            query = query.Where(t => !t.IsReversed);

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .OrderByDescending(t => t.CreatedAtUtc)
            .ThenByDescending(t => t.Id)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .Select(t => new StudentPointsTransactionDto
            {
                Id = t.Id,
                StudentId = t.StudentId,
                StudentName =
                    t.Student != null && t.Student.StudentInfo != null
                        ? (t.Student.StudentInfo.FirstName + " " + t.Student.StudentInfo.SecondName).Trim()
                        : string.Empty,
                SeasonId = t.SeasonId,
                SeasonName = t.Season != null ? t.Season.Name : null,
                Category = t.Category,
                ActivityType = t.ActivityType,
                TransactionKind = t.TransactionKind,
                Points = t.Points,
                LifetimeDelta = t.LifetimeDelta,
                AvailableDelta = t.AvailableDelta,
                SeasonDelta = t.SeasonDelta,
                Description = t.Description,
                Reason = t.Reason,
                SourceType = t.SourceType,
                SourceEntityId = t.SourceEntityId,
                AppliedRuleName = t.AppliedRuleNameSnapshot,
                QuantitySnapshot = t.QuantitySnapshot,
                UnitSnapshot = t.UnitSnapshot,
                IsReversed = t.IsReversed,
                ReversedTransactionId = t.ReversedTransactionId,
                OccurredAtUtc = t.OccurredAtUtc,
                CreatedAtUtc = t.CreatedAtUtc,
                PerformedByName =
                    t.PerformedByUser != null
                        ? (t.PerformedByUser.FirstName + " " + t.PerformedByUser.SecondName).Trim()
                        : null,
            })
            .ToListAsync(ct);

        return new PagedResult<StudentPointsTransactionDto>
        {
            Items = items,
            TotalCount = totalCount,
            PageNumber = page,
            PageSize = pageSize,
        };
    }

    public async Task<PointsDashboardSummaryDto> GetDashboardSummaryAsync(
        Guid instituteId,
        Guid? activeSeasonId,
        CancellationToken ct = default
    )
    {
        var activeRulesCount = await _context
            .PointsRules.AsNoTracking()
            .CountAsync(r => r.InstituteId == instituteId && r.IsActive, ct);

        var activeRewardsCount = await _context
            .Rewards.AsNoTracking()
            .CountAsync(r => r.InstituteId == instituteId && r.IsActive, ct);

        var pendingRedemptionsCount = await _context
            .RewardRedemptions.AsNoTracking()
            .CountAsync(
                r => r.InstituteId == instituteId && r.Status == RewardRedemptionStatus.Pending,
                ct
            );

        var availableList = await _context
            .StudentPointsBalances.AsNoTracking()
            .Where(b => b.InstituteId == instituteId)
            .Select(b => b.AvailablePoints)
            .ToListAsync(ct);

        decimal totalAvailableInCirculation = availableList.Sum();

        decimal totalSeasonAwarded = 0m;
        int participatingStudents = 0;
        if (activeSeasonId.HasValue)
        {
            var seasonStandings = await _context
                .StudentSeasonPoints.AsNoTracking()
                .Where(sp => sp.InstituteId == instituteId && sp.SeasonId == activeSeasonId.Value)
                .Select(sp => sp.SeasonPoints)
                .ToListAsync(ct);

            totalSeasonAwarded = seasonStandings.Where(p => p > 0).Sum();
            participatingStudents = seasonStandings.Count(p => p > 0);
        }

        var recentPage = await GetTransactionsPagedAsync(
            instituteId,
            new PointsTransactionFilterDto { Page = 1, PageSize = 10 },
            ct
        );

        return new PointsDashboardSummaryDto
        {
            ActiveRulesCount = activeRulesCount,
            ActiveRewardsCount = activeRewardsCount,
            PendingRedemptionsCount = pendingRedemptionsCount,
            TotalAvailablePointsInCirculation = totalAvailableInCirculation,
            TotalSeasonPointsAwarded = totalSeasonAwarded,
            ParticipatingStudentsCount = participatingStudents,
            RecentTransactions = recentPage.Items.ToList(),
        };
    }

    public async Task<(
        decimal LedgerLifetime,
        decimal LedgerAvailable,
        decimal LedgerSeason
    )> ComputeAuthoritativeLedgerTotalsAsync(
        Guid instituteId,
        Guid studentId,
        Guid? seasonId,
        CancellationToken ct = default
    )
    {
        var rows = await _context
            .StudentPointsTransactions.AsNoTracking()
            .Where(t => t.InstituteId == instituteId && t.StudentId == studentId)
            .Select(t => new
            {
                t.LifetimeDelta,
                t.AvailableDelta,
                t.SeasonDelta,
                t.SeasonId,
            })
            .ToListAsync(ct);

        decimal lifetime = rows.Sum(r => r.LifetimeDelta);
        decimal available = rows.Sum(r => r.AvailableDelta);
        decimal season = seasonId.HasValue
            ? rows.Where(r => r.SeasonId == seasonId.Value).Sum(r => r.SeasonDelta)
            : 0m;

        return (lifetime, available, season);
    }

    private async Task<StudentPointsBalance> EnsureBalanceTrackedAsync(
        Guid instituteId,
        Guid studentId,
        DateTime nowUtc,
        CancellationToken ct
    )
    {
        var balance = await _context.StudentPointsBalances.FirstOrDefaultAsync(
            b => b.StudentId == studentId,
            ct
        );

        if (balance != null)
            return balance;

        balance = new StudentPointsBalance
        {
            StudentId = studentId,
            InstituteId = instituteId,
            LifetimePoints = 0m,
            AvailablePoints = 0m,
            TotalEarnedTransactionsCount = 0,
            UpdatedAtUtc = nowUtc,
            ConcurrencyStamp = Guid.NewGuid(),
        };

        _context.StudentPointsBalances.Add(balance);
        return balance;
    }

    private async Task<StudentSeasonPoints> GetOrEnsureSeasonStandingTrackedAsync(
        Dictionary<Guid, StudentSeasonPoints> cache,
        Guid instituteId,
        Guid seasonId,
        Guid studentId,
        DateTime nowUtc,
        CancellationToken ct
    )
    {
        if (cache.TryGetValue(seasonId, out var cached))
            return cached;

        var standing = await _context.StudentSeasonPoints.FirstOrDefaultAsync(
            sp => sp.SeasonId == seasonId && sp.StudentId == studentId,
            ct
        );

        if (standing == null)
        {
            standing = new StudentSeasonPoints
            {
                Id = Guid.NewGuid(),
                InstituteId = instituteId,
                SeasonId = seasonId,
                StudentId = studentId,
                SeasonPoints = 0m,
                EarnedTransactionsCount = 0,
                AchievementsCount = 0,
                LastActivityAtUtc = nowUtc,
                ConcurrencyStamp = Guid.NewGuid(),
            };
            _context.StudentSeasonPoints.Add(standing);
        }

        cache[seasonId] = standing;
        return standing;
    }

    private static bool IsAchievementActivity(PointsActivityType type) =>
        type
            is PointsActivityType.AttendanceFullWeekBonus
                or PointsActivityType.AttendanceConsecutiveStreakBonus
                or PointsActivityType.QuranMemorizationMilestoneBonus
                or PointsActivityType.QuranRevisionCompletionBonus
                or PointsActivityType.MatnFullMemorizationCompleted
                or PointsActivityType.ExamPassed
                or PointsActivityType.ScientificProgramCompleted
                or PointsActivityType.SanadGranted
                or PointsActivityType.CompetitionWin;

    private static bool IsUniqueConstraintViolation(DbUpdateException ex)
    {
        var msg = ex.InnerException?.Message ?? ex.Message;
        return msg.Contains("UNIQUE", StringComparison.OrdinalIgnoreCase)
            || msg.Contains("duplicate key", StringComparison.OrdinalIgnoreCase)
            || msg.Contains("2601", StringComparison.OrdinalIgnoreCase)
            || msg.Contains("2627", StringComparison.OrdinalIgnoreCase);
    }
}
