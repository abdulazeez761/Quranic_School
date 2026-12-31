using System;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.Interfaces.Repositories;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Domain.Entities;

namespace Hafiz.Application.Services.Points;

public class PointsCapEnforcer : IPointsCapEnforcer
{
    private readonly IPointsLedgerRepository _ledgerRepository;

    public PointsCapEnforcer(IPointsLedgerRepository ledgerRepository)
    {
        _ledgerRepository = ledgerRepository;
    }

    public async Task<decimal> ApplyCapsAsync(
        Guid instituteId,
        Guid studentId,
        Guid sourceEntityId,
        DateTime occurredAtUtc,
        PointsRule rule,
        decimal rawPoints,
        int roundingDecimals,
        CancellationToken ct = default
    )
    {
        decimal points = Math.Round(rawPoints, roundingDecimals, MidpointRounding.AwayFromZero);

        // Caps apply only to positive earnings
        if (points <= 0m)
            return points;

        if (rule.MaxPointsPerSession.HasValue && points > rule.MaxPointsPerSession.Value)
            points = rule.MaxPointsPerSession.Value;

        if (rule.MaxPointsPerDay.HasValue)
        {
            var dayStart = occurredAtUtc.Date;
            var dayEnd = dayStart.AddDays(1);

            var alreadyAwardedToday = await _ledgerRepository.GetDailyAwardedPointsForRuleAsync(
                instituteId,
                studentId,
                rule.Id,
                dayStart,
                dayEnd,
                excludeSourceEntityId: sourceEntityId,
                ct: ct
            );

            decimal remainingDailyAllowance = Math.Max(
                0m,
                rule.MaxPointsPerDay.Value - alreadyAwardedToday
            );

            if (points > remainingDailyAllowance)
                points = remainingDailyAllowance;
        }

        return Math.Round(points, roundingDecimals, MidpointRounding.AwayFromZero);
    }
}
