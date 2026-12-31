using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Common.Helper;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;
using Hafiz.Models;

namespace Hafiz.Application.Services.Points.Evaluators;

public class ScientificProgramPointsEvaluator : IPointsActivityEvaluator
{
    public PointsActivityCategory Category => PointsActivityCategory.ScientificProgram;

    public Task<IReadOnlyList<CalculatedPointsEntry>> EvaluateAsync(
        PointsActivityEvent activity,
        IReadOnlyList<PointsRule> activeRules,
        PointsEvaluationContext context,
        CancellationToken ct = default
    )
    {
        var results = new List<CalculatedPointsEntry>();
        if (activity.IsDeletion)
            return Task.FromResult<IReadOnlyList<CalculatedPointsEntry>>(results);

        var titleSuffix = string.IsNullOrWhiteSpace(activity.SubjectTitle)
            ? string.Empty
            : $" — {activity.SubjectTitle}";

        // 1. Matn Assignment (Lesson / Memorization / Revision)
        if (activity.SourceType == PointsSourceType.MatnAssignment && !activity.IsUpcoming)
        {
            var activityType = activity.MatnPerformanceType switch
            {
                MatnPerformanceType.Mudarasah => PointsActivityType.ScientificLessonAttended,
                MatnPerformanceType.Revision => PointsActivityType.MatnRevised,
                _ => PointsActivityType.MatnMemorized,
            };

            var expectedUnit = MapMatnUnit(activity.MatnUnit);
            var matchingRules = activeRules
                .Where(r =>
                    r.ActivityType == activityType
                    && QuranWirdEvaluationHelper.SatisfiesTrigger(r, activity)
                )
                .ToList();

            var rule =
                matchingRules.FirstOrDefault(r => r.CalculationUnit == expectedUnit)
                ?? matchingRules.FirstOrDefault(r => r.CalculationUnit == PointsCalculationUnit.Fixed)
                ?? matchingRules.FirstOrDefault();

            if (rule != null && rule.PointsValue != 0m)
            {
                decimal qty =
                    rule.CalculationUnit == PointsCalculationUnit.Fixed
                        ? 1m
                        : (activity.Quantity ?? 0m);

                if (
                    qty > 0m
                    && (!rule.MinimumQuantity.HasValue || qty >= rule.MinimumQuantity.Value)
                )
                {
                    decimal raw =
                        rule.CalculationUnit == PointsCalculationUnit.Fixed
                            ? rule.PointsValue
                            : rule.PointsValue * qty;

                    string desc =
                        rule.CalculationUnit == PointsCalculationUnit.Fixed
                            ? $"{rule.Name}{titleSuffix}"
                            : $"{rule.Name}: {qty:0.##} {QuranWirdEvaluationHelper.GetUnitLabel(rule.CalculationUnit)}{titleSuffix}";

                    results.Add(
                        new CalculatedPointsEntry(
                            rule,
                            Category,
                            activityType,
                            raw,
                            rule.CalculationUnit == PointsCalculationUnit.Fixed ? null : qty,
                            rule.CalculationUnit,
                            desc
                        )
                    );
                }
            }

            return Task.FromResult<IReadOnlyList<CalculatedPointsEntry>>(results);
        }

        // 2. StudentMatnProgress milestones (Study Completed, Full Matn Memorized, Exam Passed, Program Completed)
        if (activity.SourceType == PointsSourceType.StudentMatnProgress)
        {
            if (activity.StudyCompleted)
            {
                var rule = activeRules.FirstOrDefault(r =>
                    r.ActivityType == PointsActivityType.ScientificLessonCompleted
                );
                if (rule != null && rule.PointsValue != 0m)
                {
                    results.Add(
                        new CalculatedPointsEntry(
                            rule,
                            Category,
                            PointsActivityType.ScientificLessonCompleted,
                            rule.PointsValue,
                            null,
                            PointsCalculationUnit.Fixed,
                            $"{rule.Name}{titleSuffix}",
                            CountsAsAchievement: true
                        )
                    );
                }
            }

            if (activity.FullMatnMemorized)
            {
                var rule = activeRules.FirstOrDefault(r =>
                    r.ActivityType == PointsActivityType.MatnFullMemorizationCompleted
                );
                if (rule != null && rule.PointsValue != 0m)
                {
                    results.Add(
                        new CalculatedPointsEntry(
                            rule,
                            Category,
                            PointsActivityType.MatnFullMemorizationCompleted,
                            rule.PointsValue,
                            null,
                            PointsCalculationUnit.Fixed,
                            $"{rule.Name}{titleSuffix}",
                            CountsAsAchievement: true
                        )
                    );
                }
            }

            if (activity.PassedExam)
            {
                var examRules = activeRules.Where(r =>
                    r.ActivityType == PointsActivityType.ExamPassed
                    && (
                        !r.MinimumScore.HasValue
                        || (activity.Score.HasValue && activity.Score.Value >= r.MinimumScore.Value)
                    )
                );

                var bestRule = examRules.FirstOrDefault();
                if (bestRule != null && bestRule.PointsValue != 0m)
                {
                    var scoreInfo = activity.Score.HasValue ? $" ({activity.Score.Value:0.##}%)" : string.Empty;
                    results.Add(
                        new CalculatedPointsEntry(
                            bestRule,
                            Category,
                            PointsActivityType.ExamPassed,
                            bestRule.PointsValue,
                            activity.Score,
                            PointsCalculationUnit.Fixed,
                            $"{bestRule.Name}{titleSuffix}{scoreInfo}",
                            CountsAsAchievement: true
                        )
                    );
                }
            }

            if (activity.StudyProgramCompleted)
            {
                var rule = activeRules.FirstOrDefault(r =>
                    r.ActivityType == PointsActivityType.ScientificProgramCompleted
                );
                if (rule != null && rule.PointsValue != 0m)
                {
                    results.Add(
                        new CalculatedPointsEntry(
                            rule,
                            Category,
                            PointsActivityType.ScientificProgramCompleted,
                            rule.PointsValue,
                            null,
                            PointsCalculationUnit.Fixed,
                            $"{rule.Name}{titleSuffix}",
                            CountsAsAchievement: true
                        )
                    );
                }
            }
        }

        return Task.FromResult<IReadOnlyList<CalculatedPointsEntry>>(results);
    }

    private static PointsCalculationUnit MapMatnUnit(MatnUnit? unit) =>
        unit switch
        {
            MatnUnit.Verses => PointsCalculationUnit.Verse,
            MatnUnit.Lines => PointsCalculationUnit.Line,
            MatnUnit.Pages => PointsCalculationUnit.Page,
            MatnUnit.Chapters => PointsCalculationUnit.Chapter,
            MatnUnit.Hadiths => PointsCalculationUnit.Hadith,
            _ => PointsCalculationUnit.Fixed,
        };
}

public class SanadPointsEvaluator : IPointsActivityEvaluator
{
    public PointsActivityCategory Category => PointsActivityCategory.Sanad;

    public Task<IReadOnlyList<CalculatedPointsEntry>> EvaluateAsync(
        PointsActivityEvent activity,
        IReadOnlyList<PointsRule> activeRules,
        PointsEvaluationContext context,
        CancellationToken ct = default
    )
    {
        var results = new List<CalculatedPointsEntry>();
        if (activity.IsDeletion)
            return Task.FromResult<IReadOnlyList<CalculatedPointsEntry>>(results);

        if (
            activity.SourceType == PointsSourceType.SanadSession
            && !activity.IsUpcoming
            && activity.SanadSessionResult is SanadSessionResult.Accepted or SanadSessionResult.AcceptedWithNotes
        )
        {
            var rule = activeRules.FirstOrDefault(r =>
                r.ActivityType == PointsActivityType.SanadSessionAccepted
            );
            if (rule != null && rule.PointsValue != 0m)
            {
                decimal pages = WirdPageCalculator.ToPages(
                    activity.Quantity,
                    activity.WirdUnit,
                    activity.EquivalentPages
                );
                decimal qty = rule.CalculationUnit == PointsCalculationUnit.Fixed ? 1m : pages;

                if (
                    qty > 0m
                    && (!rule.MinimumQuantity.HasValue || qty >= rule.MinimumQuantity.Value)
                )
                {
                    decimal raw =
                        rule.CalculationUnit == PointsCalculationUnit.Fixed
                            ? rule.PointsValue
                            : rule.PointsValue * qty;

                    results.Add(
                        new CalculatedPointsEntry(
                            rule,
                            Category,
                            PointsActivityType.SanadSessionAccepted,
                            raw,
                            rule.CalculationUnit == PointsCalculationUnit.Fixed ? null : qty,
                            rule.CalculationUnit,
                            $"جلسة عرض سند ({qty:0.##} صفحة)"
                        )
                    );
                }
            }
        }
        else if (activity.SourceType == PointsSourceType.SanadEvaluation && activity.PassedExam)
        {
            var rule = activeRules.FirstOrDefault(r =>
                r.ActivityType == PointsActivityType.SanadEvaluationPassed
                && (
                    !r.MinimumScore.HasValue
                    || (activity.Score.HasValue && activity.Score.Value >= r.MinimumScore.Value)
                )
            );
            if (rule != null && rule.PointsValue != 0m)
            {
                results.Add(
                    new CalculatedPointsEntry(
                        rule,
                        Category,
                        PointsActivityType.SanadEvaluationPassed,
                        rule.PointsValue,
                        activity.Score,
                        PointsCalculationUnit.Fixed,
                        rule.Name,
                        CountsAsAchievement: true
                    )
                );
            }
        }
        else if (activity.SourceType == PointsSourceType.StudentSanad && activity.SanadGranted)
        {
            var rule = activeRules.FirstOrDefault(r =>
                r.ActivityType == PointsActivityType.SanadGranted
            );
            if (rule != null && rule.PointsValue != 0m)
            {
                results.Add(
                    new CalculatedPointsEntry(
                        rule,
                        Category,
                        PointsActivityType.SanadGranted,
                        rule.PointsValue,
                        null,
                        PointsCalculationUnit.Fixed,
                        rule.Name,
                        CountsAsAchievement: true
                    )
                );
            }
        }

        return Task.FromResult<IReadOnlyList<CalculatedPointsEntry>>(results);
    }
}

/// <summary>
/// Generic extensible evaluator for Competitions and Admin-defined Custom Activities.
/// Allows adding new activities through rules configuration without modifying engine code.
/// </summary>
public class CompetitionPointsEvaluator : IPointsActivityEvaluator
{
    public PointsActivityCategory Category => PointsActivityCategory.Competition;

    public Task<IReadOnlyList<CalculatedPointsEntry>> EvaluateAsync(
        PointsActivityEvent activity,
        IReadOnlyList<PointsRule> activeRules,
        PointsEvaluationContext context,
        CancellationToken ct = default
    ) => Task.FromResult(GenericActivityEvaluatorCore.Evaluate(activity, activeRules, Category));
}

public class CustomActivityPointsEvaluator : IPointsActivityEvaluator
{
    public PointsActivityCategory Category => PointsActivityCategory.CustomActivity;

    public Task<IReadOnlyList<CalculatedPointsEntry>> EvaluateAsync(
        PointsActivityEvent activity,
        IReadOnlyList<PointsRule> activeRules,
        PointsEvaluationContext context,
        CancellationToken ct = default
    ) => Task.FromResult(GenericActivityEvaluatorCore.Evaluate(activity, activeRules, Category));
}

internal static class GenericActivityEvaluatorCore
{
    public static IReadOnlyList<CalculatedPointsEntry> Evaluate(
        PointsActivityEvent activity,
        IReadOnlyList<PointsRule> activeRules,
        PointsActivityCategory category
    )
    {
        var results = new List<CalculatedPointsEntry>();
        if (activity.IsDeletion)
            return results;

        var matching = activeRules.Where(r =>
            (!activity.SpecificActivityType.HasValue || r.ActivityType == activity.SpecificActivityType.Value)
            && (
                string.IsNullOrWhiteSpace(activity.CustomActivityCode)
                || string.Equals(
                    r.CustomActivityCode,
                    activity.CustomActivityCode,
                    StringComparison.OrdinalIgnoreCase
                )
            )
        );

        var rule = matching.FirstOrDefault();
        if (rule == null || rule.PointsValue == 0m)
            return results;

        decimal qty =
            rule.CalculationUnit == PointsCalculationUnit.Fixed
                ? 1m
                : (activity.Quantity ?? 1m);

        if (rule.MinimumQuantity.HasValue && qty < rule.MinimumQuantity.Value)
            return results;

        decimal raw =
            rule.CalculationUnit == PointsCalculationUnit.Fixed
                ? rule.PointsValue
                : rule.PointsValue * qty;

        results.Add(
            new CalculatedPointsEntry(
                rule,
                category,
                rule.ActivityType,
                raw,
                rule.CalculationUnit == PointsCalculationUnit.Fixed ? null : qty,
                rule.CalculationUnit,
                !string.IsNullOrWhiteSpace(activity.CustomDescription)
                    ? activity.CustomDescription!
                    : rule.Name,
                CountsAsAchievement: rule.ActivityType == PointsActivityType.CompetitionWin
            )
        );

        return results;
    }
}
