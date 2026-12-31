using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;

namespace Hafiz.Application.Services.Points.Evaluators;

public class MemorizationPointsEvaluator : IPointsActivityEvaluator
{
    public PointsActivityCategory Category => PointsActivityCategory.Memorization;

    public Task<IReadOnlyList<CalculatedPointsEntry>> EvaluateAsync(
        PointsActivityEvent activity,
        IReadOnlyList<PointsRule> activeRules,
        PointsEvaluationContext context,
        CancellationToken ct = default
    )
    {
        var entries = QuranWirdEvaluationHelper.EvaluateQuranWird(
            activity,
            activeRules,
            Category,
            PointsActivityType.QuranMemorization,
            PointsActivityType.QuranMemorizationQualityBonus,
            PointsActivityType.QuranMemorizationMilestoneBonus,
            "حفظ جديد"
        );
        return Task.FromResult(entries);
    }
}

public class RevisionPointsEvaluator : IPointsActivityEvaluator
{
    public PointsActivityCategory Category => PointsActivityCategory.Revision;

    public Task<IReadOnlyList<CalculatedPointsEntry>> EvaluateAsync(
        PointsActivityEvent activity,
        IReadOnlyList<PointsRule> activeRules,
        PointsEvaluationContext context,
        CancellationToken ct = default
    )
    {
        var entries = QuranWirdEvaluationHelper.EvaluateQuranWird(
            activity,
            activeRules,
            Category,
            PointsActivityType.QuranRevision,
            PointsActivityType.QuranRevisionQualityBonus,
            PointsActivityType.QuranRevisionCompletionBonus,
            "مراجعة القرآن"
        );
        return Task.FromResult(entries);
    }
}

public class TajwidPointsEvaluator : IPointsActivityEvaluator
{
    public PointsActivityCategory Category => PointsActivityCategory.Tajwid;

    public Task<IReadOnlyList<CalculatedPointsEntry>> EvaluateAsync(
        PointsActivityEvent activity,
        IReadOnlyList<PointsRule> activeRules,
        PointsEvaluationContext context,
        CancellationToken ct = default
    )
    {
        var entries = QuranWirdEvaluationHelper.EvaluateQuranWird(
            activity,
            activeRules,
            Category,
            PointsActivityType.QuranTajwid,
            null,
            null,
            "تلاوة وتجويد"
        );
        return Task.FromResult(entries);
    }
}
