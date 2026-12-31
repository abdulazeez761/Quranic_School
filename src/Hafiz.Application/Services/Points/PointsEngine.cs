using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.Interfaces.Repositories;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Hafiz.Application.Services.Points;

public class PointsEngine : IPointsEngine
{
    private readonly IPointsSettingsService _settingsService;
    private readonly IPointsRuleRepository _ruleRepository;
    private readonly IPointsSeasonService _seasonService;
    private readonly IPointsLedgerRepository _ledgerRepository;
    private readonly IPointsCapEnforcer _capEnforcer;
    private readonly IPointsRealtimeNotifier _realtimeNotifier;
    private readonly Dictionary<PointsActivityCategory, IPointsActivityEvaluator> _evaluators;
    private readonly ILogger<PointsEngine> _logger;

    public PointsEngine(
        IPointsSettingsService settingsService,
        IPointsRuleRepository ruleRepository,
        IPointsSeasonService seasonService,
        IPointsLedgerRepository ledgerRepository,
        IPointsCapEnforcer capEnforcer,
        IEnumerable<IPointsActivityEvaluator> evaluators,
        IPointsRealtimeNotifier realtimeNotifier,
        ILogger<PointsEngine> logger
    )
    {
        _settingsService = settingsService;
        _ruleRepository = ruleRepository;
        _seasonService = seasonService;
        _ledgerRepository = ledgerRepository;
        _capEnforcer = capEnforcer;
        _realtimeNotifier = realtimeNotifier;
        _evaluators = evaluators.ToDictionary(e => e.Category, e => e);
        _logger = logger;
    }

    public async Task<PointsEngineResult> ProcessActivityAsync(
        PointsActivityEvent activity,
        CancellationToken ct = default
    )
    {
        if (activity.InstituteId == Guid.Empty || activity.StudentId == Guid.Empty)
            return new PointsEngineResult(false, false, 0m, 0, 0, "بيانات المعهد أو الطالب غير مكتملة.");

        var settings = await _settingsService.GetAsync(activity.InstituteId, ct);
        if (!settings.IsEnabled && !activity.IsDeletion)
            return new PointsEngineResult(false, true, 0m, 0, 0, "نظام النقاط غير مفعّل في هذا المركز.");

        var signature = BuildStateSignature(activity);
        var existingActive = await _ledgerRepository.GetActiveSourceTransactionsAsync(
            activity.InstituteId,
            activity.SourceType,
            activity.SourceEntityId,
            ct
        );

        // 1. Handle activity deletion: immutably reverse all active ledger transactions for this source
        if (activity.IsDeletion)
        {
            if (existingActive.Count == 0)
                return new PointsEngineResult(true, true, 0m, 0, 0, "لا توجد قيود سابقة لعكسها.");

            var delCommit = await _ledgerRepository.CommitReconciliationAsync(
                new LedgerReconciliationCommand(
                    InstituteId: activity.InstituteId,
                    StudentId: activity.StudentId,
                    SeasonId: null,
                    SourceType: activity.SourceType,
                    SourceEntityId: activity.SourceEntityId,
                    SourceStateSignature: signature,
                    OccurredAtUtc: activity.OccurredAtUtc,
                    PerformedByUserId: activity.PerformedByUserId,
                    AllowNegativeBalance: true, // Reversals must always mirror original deltas faithfully
                    TransactionIdsToReverse: existingActive.Select(t => t.Id).ToList(),
                    NewEntries: Array.Empty<ProposedLedgerEntry>(),
                    ReversalReason: "عكس نقاط بسبب حذف النشاط المصدر"
                ),
                ct
            );

            if (delCommit.Success && (delCommit.TransactionsCreated > 0 || delCommit.TransactionsReversed > 0))
            {
                await _realtimeNotifier.PublishInstituteUpdateAsync(
                    activity.InstituteId,
                    new PointsRealtimeEvent(PointsRealtimeEventType.PointsChanged, activity.StudentId),
                    ct
                );
            }

            return new PointsEngineResult(
                delCommit.Success,
                delCommit.WasIdempotentSkip,
                delCommit.NetAvailableDelta,
                delCommit.TransactionsCreated,
                delCommit.TransactionsReversed,
                delCommit.Message
            );
        }

        // 2. Idempotency fast-path: identical activity state already recorded (also protects past awards from rule edits)
        if (
            existingActive.Count > 0
            && existingActive.All(t =>
                string.Equals(t.SourceStateSignature, signature, StringComparison.Ordinal)
            )
        )
        {
            return new PointsEngineResult(
                true,
                true,
                0m,
                0,
                0,
                "تمت معالجة هذا النشاط بنفس الحالة مسبقاً."
            );
        }

        // 3. Locate strategy evaluator for this category
        if (!_evaluators.TryGetValue(activity.Category, out var evaluator))
        {
            _logger.LogWarning(
                "No IPointsActivityEvaluator registered for category {Category}",
                activity.Category
            );
            return new PointsEngineResult(false, false, 0m, 0, 0, "لا يوجد مقيم مسجل لهذه الفئة.");
        }

        var activeRules = await _ruleRepository.GetActiveApplicableRulesAsync(
            activity.InstituteId,
            activity.Category,
            activity.OccurredAtUtc,
            ct
        );

        var evalContext = new PointsEvaluationContext(settings.RoundingDecimals, activity.OccurredAtUtc);
        var calculated = await evaluator.EvaluateAsync(activity, activeRules, evalContext, ct);

        // If state changed and no new points apply (e.g., attendance set to Excused=0 or Pending, or wird set back to notSet),
        // reverse previous active transactions cleanly.
        if (calculated.Count == 0 && existingActive.Count == 0)
        {
            return new PointsEngineResult(true, true, 0m, 0, 0, "لا تنطبق قواعد نقاط على هذا النشاط.");
        }

        var activeSeason = await _seasonService.EnsureActiveSeasonAsync(
            activity.InstituteId,
            activity.OccurredAtUtc,
            ct
        );

        var versionStamp =
            existingActive.Count > 0
                ? $"V{existingActive.Max(t => t.CreatedAtUtc.Ticks)}"
                : "V0";

        var proposedEntries = new List<ProposedLedgerEntry>();
        foreach (var item in calculated)
        {
            decimal cappedPoints = await _capEnforcer.ApplyCapsAsync(
                activity.InstituteId,
                activity.StudentId,
                activity.SourceEntityId,
                activity.OccurredAtUtc,
                item.Rule,
                item.RawPoints,
                settings.RoundingDecimals,
                ct
            );

            if (cappedPoints == 0m)
                continue;

            bool isAward = cappedPoints > 0m;
            var keySuffix = string.IsNullOrWhiteSpace(item.KeySuffix) ? "" : $":{item.KeySuffix}";
            var idempotencyKey =
                $"SRC:{(int)activity.SourceType}:{activity.SourceEntityId:N}:{versionStamp}:R{item.Rule.Id:N}{keySuffix}";

            proposedEntries.Add(
                new ProposedLedgerEntry(
                    Category: item.Category,
                    ActivityType: item.ActivityType,
                    TransactionKind: isAward
                        ? PointsTransactionKind.ActivityAward
                        : PointsTransactionKind.ActivityDeduction,
                    Points: cappedPoints,
                    LifetimeDelta: isAward ? cappedPoints : 0m,
                    AvailableDelta: cappedPoints,
                    SeasonDelta: cappedPoints,
                    Description: item.Description,
                    Reason: null,
                    AppliedRuleId: item.Rule.Id,
                    AppliedRuleNameSnapshot: item.Rule.Name,
                    QuantitySnapshot: item.QuantityUsed,
                    UnitSnapshot: item.UnitUsed,
                    IdempotencyKey: idempotencyKey,
                    CountsAsAchievement: item.CountsAsAchievement
                )
            );
        }

        var commit = await _ledgerRepository.CommitReconciliationAsync(
            new LedgerReconciliationCommand(
                InstituteId: activity.InstituteId,
                StudentId: activity.StudentId,
                SeasonId: activeSeason.Id,
                SourceType: activity.SourceType,
                SourceEntityId: activity.SourceEntityId,
                SourceStateSignature: signature,
                OccurredAtUtc: activity.OccurredAtUtc,
                PerformedByUserId: activity.PerformedByUserId,
                AllowNegativeBalance: settings.AllowNegativeBalance,
                TransactionIdsToReverse: existingActive.Select(t => t.Id).ToList(),
                NewEntries: proposedEntries,
                ReversalReason: existingActive.Count > 0 ? "تعديل بيانات النشاط المصدر" : null
            ),
            ct
        );

        if (commit.Success && (commit.TransactionsCreated > 0 || commit.TransactionsReversed > 0))
        {
            await _realtimeNotifier.PublishInstituteUpdateAsync(
                activity.InstituteId,
                new PointsRealtimeEvent(PointsRealtimeEventType.PointsChanged, activity.StudentId),
                ct
            );
        }

        return new PointsEngineResult(
            commit.Success,
            commit.WasIdempotentSkip,
            commit.NetAvailableDelta,
            commit.TransactionsCreated,
            commit.TransactionsReversed,
            commit.Message
        );
    }

    private static string BuildStateSignature(PointsActivityEvent e)
    {
        if (e.IsDeletion)
            return $"DEL:{(int)e.SourceType}:{e.SourceEntityId:N}";

        return e.SourceType switch
        {
            PointsSourceType.StudentAttendance =>
                $"ATT:{(int?)e.AttendanceStatus}:{e.ActivityDate:yyyyMMdd}",
            PointsSourceType.WirdAssignment =>
                $"WIRD:{(int?)e.WirdType}:{(int?)e.WirdUnit}:{e.Quantity:0.##}:{e.EquivalentPages:0.##}:{(int?)e.Quality}:{(e.IsCompleted ? 1 : 0)}:{(e.IsUpcoming ? 1 : 0)}",
            PointsSourceType.MatnAssignment =>
                $"MATN:{(int?)e.MatnPerformanceType}:{(int?)e.MatnUnit}:{e.Quantity:0.##}:{(int?)e.Quality}:{(e.IsCompleted ? 1 : 0)}:{(e.IsUpcoming ? 1 : 0)}",
            PointsSourceType.StudentMatnProgress =>
                $"MP:{(e.StudyCompleted ? 1 : 0)}:{(e.FullMatnMemorized ? 1 : 0)}:{(e.PassedExam ? 1 : 0)}:{e.Score:0.##}:{(e.StudyProgramCompleted ? 1 : 0)}",
            PointsSourceType.SanadSession =>
                $"SS:{(int?)e.SanadSessionResult}:{(int?)e.WirdUnit}:{e.Quantity:0.##}:{e.EquivalentPages:0.##}:{(int?)e.Quality}:{(e.IsUpcoming ? 1 : 0)}",
            PointsSourceType.SanadEvaluation =>
                $"SE:{(e.PassedExam ? 1 : 0)}:{e.Score:0.##}",
            PointsSourceType.StudentSanad =>
                $"SG:{(e.SanadGranted ? 1 : 0)}",
            _ =>
                $"CUSTOM:{(int?)e.SpecificActivityType}:{e.CustomActivityCode}:{e.Quantity:0.##}",
        };
    }
}
