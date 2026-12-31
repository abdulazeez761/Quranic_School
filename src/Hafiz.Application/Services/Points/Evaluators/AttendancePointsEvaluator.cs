using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;
using Hafiz.Models;
using Hafiz.Repositories.Interfaces;

namespace Hafiz.Application.Services.Points.Evaluators;

public class AttendancePointsEvaluator : IPointsActivityEvaluator
{
    private readonly IStudentAttendanceRepository _attendanceRepository;

    public AttendancePointsEvaluator(IStudentAttendanceRepository attendanceRepository)
    {
        _attendanceRepository = attendanceRepository;
    }

    public PointsActivityCategory Category => PointsActivityCategory.Attendance;

    public async Task<IReadOnlyList<CalculatedPointsEntry>> EvaluateAsync(
        PointsActivityEvent activity,
        IReadOnlyList<PointsRule> activeRules,
        PointsEvaluationContext context,
        CancellationToken ct = default
    )
    {
        var results = new List<CalculatedPointsEntry>();
        if (activity.IsDeletion || !activity.AttendanceStatus.HasValue)
            return results;

        var status = activity.AttendanceStatus.Value;
        var dateText = (activity.ActivityDate ?? activity.OccurredAtUtc).ToString("yyyy-MM-dd");

        switch (status)
        {
            case AttendanceStatus.Present:
            {
                var presentRule = activeRules.FirstOrDefault(r =>
                    r.ActivityType == PointsActivityType.AttendancePresent
                );
                if (presentRule != null && presentRule.PointsValue != 0m)
                {
                    results.Add(
                        new CalculatedPointsEntry(
                            presentRule,
                            Category,
                            PointsActivityType.AttendancePresent,
                            presentRule.PointsValue,
                            1m,
                            PointsCalculationUnit.Fixed,
                            $"حضور الحلقة بتاريخ {dateText}"
                        )
                    );
                }

                var onTimeRule = activeRules.FirstOrDefault(r =>
                    r.ActivityType == PointsActivityType.AttendanceOnTimeBonus
                );
                if (onTimeRule != null && onTimeRule.PointsValue != 0m)
                {
                    results.Add(
                        new CalculatedPointsEntry(
                            onTimeRule,
                            Category,
                            PointsActivityType.AttendanceOnTimeBonus,
                            onTimeRule.PointsValue,
                            1m,
                            PointsCalculationUnit.Fixed,
                            $"مكافأة الحضور في الوقت المحدد بتاريخ {dateText}"
                        )
                    );
                }

                await EvaluateStreakBonusesAsync(activity, activeRules, results, ct);
                break;
            }

            case AttendanceStatus.Late:
            {
                var lateRule = activeRules.FirstOrDefault(r =>
                    r.ActivityType == PointsActivityType.AttendanceLate
                );

                // If lateRule is a negative deduction, apply base AttendancePresent + Late deduction.
                // If lateRule is positive/zero, apply it directly as the late-attendance reward.
                if (lateRule != null && lateRule.PointsValue < 0m)
                {
                    var presentRule = activeRules.FirstOrDefault(r =>
                        r.ActivityType == PointsActivityType.AttendancePresent
                    );
                    if (presentRule != null && presentRule.PointsValue != 0m)
                    {
                        results.Add(
                            new CalculatedPointsEntry(
                                presentRule,
                                Category,
                                PointsActivityType.AttendancePresent,
                                presentRule.PointsValue,
                                1m,
                                PointsCalculationUnit.Fixed,
                                $"حضور الحلقة (متأخراً) بتاريخ {dateText}"
                            )
                        );
                    }

                    results.Add(
                        new CalculatedPointsEntry(
                            lateRule,
                            Category,
                            PointsActivityType.AttendanceLate,
                            lateRule.PointsValue,
                            1m,
                            PointsCalculationUnit.Fixed,
                            $"خصم التأخير عن الحلقة بتاريخ {dateText}"
                        )
                    );
                }
                else if (lateRule != null && lateRule.PointsValue > 0m)
                {
                    results.Add(
                        new CalculatedPointsEntry(
                            lateRule,
                            Category,
                            PointsActivityType.AttendanceLate,
                            lateRule.PointsValue,
                            1m,
                            PointsCalculationUnit.Fixed,
                            $"حضور متأخر بتاريخ {dateText}"
                        )
                    );
                }

                await EvaluateStreakBonusesAsync(activity, activeRules, results, ct);
                break;
            }

            case AttendanceStatus.Absent:
            {
                var absentRule = activeRules.FirstOrDefault(r =>
                    r.ActivityType == PointsActivityType.AttendanceUnexcusedAbsence
                );
                if (absentRule != null && absentRule.PointsValue != 0m)
                {
                    results.Add(
                        new CalculatedPointsEntry(
                            absentRule,
                            Category,
                            PointsActivityType.AttendanceUnexcusedAbsence,
                            absentRule.PointsValue,
                            1m,
                            PointsCalculationUnit.Fixed,
                            $"خصم الغياب بدون عذر بتاريخ {dateText}"
                        )
                    );
                }
                break;
            }

            case AttendanceStatus.Excused:
            {
                var excusedRule = activeRules.FirstOrDefault(r =>
                    r.ActivityType == PointsActivityType.AttendanceExcusedAbsence
                );
                if (excusedRule != null && excusedRule.PointsValue != 0m)
                {
                    results.Add(
                        new CalculatedPointsEntry(
                            excusedRule,
                            Category,
                            PointsActivityType.AttendanceExcusedAbsence,
                            excusedRule.PointsValue,
                            1m,
                            PointsCalculationUnit.Fixed,
                            $"غياب بعذر بتاريخ {dateText}"
                        )
                    );
                }
                break;
            }
        }

        return results;
    }

    private async Task EvaluateStreakBonusesAsync(
        PointsActivityEvent activity,
        IReadOnlyList<PointsRule> activeRules,
        List<CalculatedPointsEntry> results,
        CancellationToken ct
    )
    {
        var streakRules = activeRules
            .Where(r =>
                r.ActivityType
                    is PointsActivityType.AttendanceFullWeekBonus
                        or PointsActivityType.AttendanceConsecutiveStreakBonus
                && r.PointsValue != 0m
                && r.MinimumQuantity.HasValue
                && r.MinimumQuantity.Value >= 2m
            )
            .ToList();

        if (streakRules.Count == 0)
            return;

        var targetDate = (activity.ActivityDate ?? activity.OccurredAtUtc).Date;
        int maxLookbackDays = streakRules.Max(r => r.ThresholdPeriodDays ?? 60);
        var history = await _attendanceRepository.GetRecentAttendanceForStudentAsync(
            activity.StudentId,
            targetDate.AddDays(-maxLookbackDays),
            targetDate,
            ct
        );

        // Group by calendar date (if student attends multiple classes on same day, best status wins)
        var byDate = history
            .GroupBy(a => a.Date.Date)
            .OrderByDescending(g => g.Key)
            .Select(g => new
            {
                Date = g.Key,
                Attended = g.Any(a =>
                    a.Status == AttendanceStatus.Present || a.Status == AttendanceStatus.Late
                ),
                UnexcusedAbsent = g.Any(a => a.Status == AttendanceStatus.Absent)
                    && !g.Any(a =>
                        a.Status == AttendanceStatus.Present || a.Status == AttendanceStatus.Late
                    ),
            })
            .ToList();

        foreach (var rule in streakRules)
        {
            int requiredCount = (int)Math.Ceiling(rule.MinimumQuantity!.Value);
            DateTime windowStart = rule.ThresholdPeriodDays.HasValue
                ? targetDate.AddDays(-(rule.ThresholdPeriodDays.Value - 1))
                : DateTime.MinValue;

            int consecutiveAttended = 0;
            foreach (var day in byDate)
            {
                if (day.Date < windowStart)
                    break;
                if (day.UnexcusedAbsent)
                    break;
                if (day.Attended)
                    consecutiveAttended++;
            }

            if (consecutiveAttended >= requiredCount && consecutiveAttended % requiredCount == 0)
            {
                results.Add(
                    new CalculatedPointsEntry(
                        rule,
                        Category,
                        rule.ActivityType,
                        rule.PointsValue,
                        consecutiveAttended,
                        PointsCalculationUnit.Session,
                        $"{rule.Name} ({consecutiveAttended} جلسات متتالية)",
                        CountsAsAchievement: true
                    )
                );
            }
        }
    }
}
