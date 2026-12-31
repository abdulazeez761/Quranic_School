using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;
using Hafiz.Models;

namespace Hafiz.Application.Interfaces.Services.Points;

/// <summary>
/// Normalized domain activity payload evaluated by the Points Engine.
/// </summary>
public sealed class PointsActivityEvent
{
    public Guid InstituteId { get; init; }
    public Guid StudentId { get; init; }
    public PointsActivityCategory Category { get; init; }
    public PointsSourceType SourceType { get; init; }
    public Guid SourceEntityId { get; init; }
    public DateTime OccurredAtUtc { get; init; } = DateTime.UtcNow;
    public Guid? PerformedByUserId { get; init; }
    public bool IsDeletion { get; init; }

    // Attendance context
    public AttendanceStatus? AttendanceStatus { get; init; }
    public Guid? ClassId { get; init; }
    public DateTime? ActivityDate { get; init; }

    // Quran Wird / Sanad quantity context
    public AssignmentType? WirdType { get; init; }
    public WirdUnit? WirdUnit { get; init; }
    public decimal? Quantity { get; init; }
    public decimal? EquivalentPages { get; init; }
    public AssignmentStatus? Quality { get; init; }
    public bool IsCompleted { get; init; }
    public bool IsUpcoming { get; init; }

    // Scientific program / Matn context
    public MatnPerformanceType? MatnPerformanceType { get; init; }
    public MatnUnit? MatnUnit { get; init; }
    public decimal? Score { get; init; }
    public bool PassedExam { get; init; }
    public bool StudyCompleted { get; init; }
    public bool FullMatnMemorized { get; init; }
    public bool StudyProgramCompleted { get; init; }
    public string? SubjectTitle { get; init; }

    // Sanad context
    public SanadSessionResult? SanadSessionResult { get; init; }
    public bool SanadGranted { get; init; }

    // Extensible custom / competition context
    public PointsActivityType? SpecificActivityType { get; init; }
    public string? CustomActivityCode { get; init; }
    public string? CustomDescription { get; init; }
}

public sealed record PointsEvaluationContext(
    int RoundingDecimals,
    DateTime EvaluatedAtUtc
);

public sealed record CalculatedPointsEntry(
    PointsRule Rule,
    PointsActivityCategory Category,
    PointsActivityType ActivityType,
    decimal RawPoints,
    decimal? QuantityUsed,
    PointsCalculationUnit? UnitUsed,
    string Description,
    bool CountsAsAchievement = false,
    string? KeySuffix = null
);

public sealed record PointsEngineResult(
    bool Processed,
    bool WasIdempotentSkip,
    decimal NetPointsApplied,
    int TransactionsCreated,
    int TransactionsReversed,
    string Message
);

/// <summary>
/// Open/Closed strategy interface for evaluating points for an activity category.
/// Add new categories by implementing and registering an evaluator without modifying PointsEngine.
/// </summary>
public interface IPointsActivityEvaluator
{
    PointsActivityCategory Category { get; }

    Task<IReadOnlyList<CalculatedPointsEntry>> EvaluateAsync(
        PointsActivityEvent activity,
        IReadOnlyList<PointsRule> activeRules,
        PointsEvaluationContext context,
        CancellationToken ct = default
    );
}

public interface IPointsCapEnforcer
{
    Task<decimal> ApplyCapsAsync(
        Guid instituteId,
        Guid studentId,
        Guid sourceEntityId,
        DateTime occurredAtUtc,
        PointsRule rule,
        decimal rawPoints,
        int roundingDecimals,
        CancellationToken ct = default
    );
}

public interface IPointsEngine
{
    Task<PointsEngineResult> ProcessActivityAsync(
        PointsActivityEvent activity,
        CancellationToken ct = default
    );
}
