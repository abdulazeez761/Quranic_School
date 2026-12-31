using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.Common;
using Hafiz.Application.DTO.Points;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;

namespace Hafiz.Application.Interfaces.Repositories;

/// <summary>
/// Atomic financial-ledger persistence for points transactions, balances, and season standings.
/// </summary>
public interface IPointsLedgerRepository
{
    Task<List<StudentPointsTransaction>> GetActiveSourceTransactionsAsync(
        Guid instituteId,
        PointsSourceType sourceType,
        Guid sourceEntityId,
        CancellationToken ct = default
    );

    Task<decimal> GetDailyAwardedPointsForRuleAsync(
        Guid instituteId,
        Guid studentId,
        Guid ruleId,
        DateTime utcDayStart,
        DateTime utcDayEndExclusive,
        Guid? excludeSourceEntityId = null,
        CancellationToken ct = default
    );

    Task<StudentPointsBalance?> GetBalanceAsync(
        Guid instituteId,
        Guid studentId,
        CancellationToken ct = default
    );

    Task<StudentSeasonPoints?> GetSeasonStandingAsync(
        Guid instituteId,
        Guid seasonId,
        Guid studentId,
        CancellationToken ct = default
    );

    /// <summary>
    /// Atomically reverses superseded transactions (if any), inserts new immutable ledger entries,
    /// enforces non-negative balance policy when required, and updates StudentPointsBalance
    /// and StudentSeasonPoints inside a single database transaction.
    /// </summary>
    Task<LedgerCommitResult> CommitReconciliationAsync(
        LedgerReconciliationCommand command,
        CancellationToken ct = default
    );

    /// <summary>
    /// Atomically inserts a single standalone ledger transaction (e.g., manual credit/debit)
    /// and updates balance + optional season standing.
    /// </summary>
    Task<LedgerCommitResult> CommitStandaloneTransactionAsync(
        StandaloneLedgerCommand command,
        CancellationToken ct = default
    );

    Task<PagedResult<StudentPointsTransactionDto>> GetTransactionsPagedAsync(
        Guid instituteId,
        PointsTransactionFilterDto filter,
        CancellationToken ct = default
    );

    Task<PointsDashboardSummaryDto> GetDashboardSummaryAsync(
        Guid instituteId,
        Guid? activeSeasonId,
        CancellationToken ct = default
    );

    /// <summary>
    /// Verifies balance projection accuracy directly against SUM of ledger deltas (for auditing & tests).
    /// </summary>
    Task<(decimal LedgerLifetime, decimal LedgerAvailable, decimal LedgerSeason)> ComputeAuthoritativeLedgerTotalsAsync(
        Guid instituteId,
        Guid studentId,
        Guid? seasonId,
        CancellationToken ct = default
    );
}

public sealed record ProposedLedgerEntry(
    PointsActivityCategory Category,
    PointsActivityType ActivityType,
    PointsTransactionKind TransactionKind,
    decimal Points,
    decimal LifetimeDelta,
    decimal AvailableDelta,
    decimal SeasonDelta,
    string Description,
    string? Reason,
    Guid? AppliedRuleId,
    string? AppliedRuleNameSnapshot,
    decimal? QuantitySnapshot,
    PointsCalculationUnit? UnitSnapshot,
    string IdempotencyKey,
    bool CountsAsAchievement
);

public sealed record LedgerReconciliationCommand(
    Guid InstituteId,
    Guid StudentId,
    Guid? SeasonId,
    PointsSourceType SourceType,
    Guid SourceEntityId,
    string SourceStateSignature,
    DateTime OccurredAtUtc,
    Guid? PerformedByUserId,
    bool AllowNegativeBalance,
    IReadOnlyList<Guid> TransactionIdsToReverse,
    IReadOnlyList<ProposedLedgerEntry> NewEntries,
    string? ReversalReason
);

public sealed record StandaloneLedgerCommand(
    Guid InstituteId,
    Guid StudentId,
    Guid? SeasonId,
    PointsSourceType SourceType,
    Guid? SourceEntityId,
    DateTime OccurredAtUtc,
    Guid? PerformedByUserId,
    bool AllowNegativeBalance,
    ProposedLedgerEntry Entry
);

public sealed record LedgerCommitResult(
    bool Success,
    string Message,
    bool WasIdempotentSkip = false,
    int TransactionsCreated = 0,
    int TransactionsReversed = 0,
    decimal NetAvailableDelta = 0m,
    Guid? PrimaryTransactionId = null
);
