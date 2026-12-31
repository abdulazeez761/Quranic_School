using System;
using System.Collections.Generic;
using System.Linq;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Common.Helper;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;
using Hafiz.Models;

namespace Hafiz.Application.Services.Points.Evaluators;

/// <summary>
/// Shared DRY helper for evaluating Quran quantity, quality bonuses, and milestones
/// using the existing WirdPageCalculator and AssignmentStatus conventions.
/// </summary>
internal static class QuranWirdEvaluationHelper
{
    public static bool SatisfiesTrigger(PointsRule rule, PointsActivityEvent activity)
    {
        if (activity.IsUpcoming)
            return false;

        return rule.TriggerTiming switch
        {
            PointsAwardTrigger.OnActivityRecorded => true,
            PointsAwardTrigger.OnActivityCompleted => activity.IsCompleted
                || (activity.Quality.HasValue && activity.Quality.Value != AssignmentStatus.notSet),
            PointsAwardTrigger.OnEvaluationPassed => activity.Quality.HasValue
                && activity.Quality.Value >= AssignmentStatus.fair,
            _ => activity.IsCompleted,
        };
    }

    public static PointsCalculationUnit MapWirdUnit(WirdUnit? unit) =>
        unit switch
        {
            WirdUnit.Juz => PointsCalculationUnit.Juz,
            WirdUnit.Ayahs => PointsCalculationUnit.Ayah,
            _ => PointsCalculationUnit.Page,
        };

    public static decimal? ResolveQuantityForUnit(
        PointsActivityEvent activity,
        PointsCalculationUnit targetUnit
    )
    {
        decimal pages = WirdPageCalculator.ToPages(
            activity.Quantity,
            activity.WirdUnit,
            activity.EquivalentPages
        );

        return targetUnit switch
        {
            PointsCalculationUnit.Fixed => 1m,
            PointsCalculationUnit.Page => pages > 0m ? pages : null,
            PointsCalculationUnit.Juz => activity.WirdUnit == WirdUnit.Juz && activity.Quantity > 0m
                ? activity.Quantity.Value
                : (pages > 0m ? pages / WirdPageCalculator.PagesPerJuz : null),
            PointsCalculationUnit.Ayah => activity.WirdUnit == WirdUnit.Ayahs
                && activity.Quantity > 0m
                ? activity.Quantity.Value
                : null,
            _ => activity.Quantity,
        };
    }

    public static IReadOnlyList<CalculatedPointsEntry> EvaluateQuranWird(
        PointsActivityEvent activity,
        IReadOnlyList<PointsRule> activeRules,
        PointsActivityCategory category,
        PointsActivityType baseType,
        PointsActivityType? qualityBonusType,
        PointsActivityType? milestoneBonusType,
        string arabicLabel
    )
    {
        var results = new List<CalculatedPointsEntry>();
        if (activity.IsDeletion || activity.IsUpcoming)
            return results;

        // 1. Primary quantity-based rule: prefer exact unit match, fall back to Page equivalent or Fixed
        var baseRules = activeRules
            .Where(r => r.ActivityType == baseType && SatisfiesTrigger(r, activity))
            .ToList();

        var nativeUnit = MapWirdUnit(activity.WirdUnit);
        PointsRule? selectedBaseRule =
            baseRules.FirstOrDefault(r => r.CalculationUnit == nativeUnit)
            ?? baseRules.FirstOrDefault(r => r.CalculationUnit == PointsCalculationUnit.Page)
            ?? baseRules.FirstOrDefault(r => r.CalculationUnit == PointsCalculationUnit.Fixed);

        bool qualifiedBase = false;
        if (selectedBaseRule != null)
        {
            var qty = ResolveQuantityForUnit(activity, selectedBaseRule.CalculationUnit);
            if (qty.HasValue && qty.Value > 0m)
            {
                bool meetsMin =
                    !selectedBaseRule.MinimumQuantity.HasValue
                    || qty.Value >= selectedBaseRule.MinimumQuantity.Value;

                if (meetsMin)
                {
                    qualifiedBase = true;
                    decimal raw =
                        selectedBaseRule.CalculationUnit == PointsCalculationUnit.Fixed
                            ? selectedBaseRule.PointsValue
                            : selectedBaseRule.PointsValue * qty.Value;

                    if (raw != 0m)
                    {
                        string unitLabel = GetUnitLabel(selectedBaseRule.CalculationUnit);
                        string desc =
                            selectedBaseRule.CalculationUnit == PointsCalculationUnit.Fixed
                                ? $"{arabicLabel}"
                                : $"{arabicLabel}: {qty.Value:0.##} {unitLabel}";

                        results.Add(
                            new CalculatedPointsEntry(
                                selectedBaseRule,
                                category,
                                baseType,
                                raw,
                                qty.Value,
                                selectedBaseRule.CalculationUnit,
                                desc
                            )
                        );
                    }
                }
            }
        }

        // 2. Quality bonus rules (only when evaluated & qualified)
        if (
            qualityBonusType.HasValue
            && activity.Quality.HasValue
            && activity.Quality.Value != AssignmentStatus.notSet
            && (qualifiedBase || selectedBaseRule == null)
        )
        {
            var qualityRule = activeRules.FirstOrDefault(r =>
                r.ActivityType == qualityBonusType.Value
                && r.RequiredQuality == activity.Quality.Value
                && SatisfiesTrigger(r, activity)
            );

            if (qualityRule != null && qualityRule.PointsValue != 0m)
            {
                results.Add(
                    new CalculatedPointsEntry(
                        qualityRule,
                        category,
                        qualityBonusType.Value,
                        qualityRule.PointsValue,
                        null,
                        PointsCalculationUnit.Fixed,
                        $"{qualityRule.Name} ({GetQualityLabel(activity.Quality.Value)})"
                    )
                );
            }
        }

        // 3. Milestone / completion bonus rules (e.g., memorizing >= 2 pages or revising >= 1 juz)
        if (milestoneBonusType.HasValue)
        {
            var milestoneRules = activeRules.Where(r =>
                r.ActivityType == milestoneBonusType.Value && SatisfiesTrigger(r, activity)
            );

            foreach (var mRule in milestoneRules)
            {
                var qty = ResolveQuantityForUnit(activity, mRule.CalculationUnit);
                if (!qty.HasValue || qty.Value <= 0m)
                    continue;

                if (mRule.MinimumQuantity.HasValue && qty.Value < mRule.MinimumQuantity.Value)
                    continue;

                if (mRule.PointsValue != 0m)
                {
                    results.Add(
                        new CalculatedPointsEntry(
                            mRule,
                            category,
                            milestoneBonusType.Value,
                            mRule.PointsValue,
                            qty.Value,
                            mRule.CalculationUnit,
                            mRule.Name,
                            CountsAsAchievement: true
                        )
                    );
                }
            }
        }

        return results;
    }

    public static string GetUnitLabel(PointsCalculationUnit unit) =>
        unit switch
        {
            PointsCalculationUnit.Page => "صفحة",
            PointsCalculationUnit.Juz => "جزء",
            PointsCalculationUnit.Ayah => "آية",
            PointsCalculationUnit.Verse => "بيت",
            PointsCalculationUnit.Line => "سطر",
            PointsCalculationUnit.Chapter => "باب",
            PointsCalculationUnit.Hadith => "حديث",
            PointsCalculationUnit.Session => "جلسة",
            _ => "نشاط",
        };

    public static string GetQualityLabel(AssignmentStatus status) =>
        status switch
        {
            AssignmentStatus.excellent => "ممتاز",
            AssignmentStatus.veryGood => "جيد جداً",
            AssignmentStatus.good => "جيد",
            AssignmentStatus.fair => "مقبول",
            AssignmentStatus.poor => "ضعيف",
            _ => "غير مقيم",
        };
}
