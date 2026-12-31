using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;

namespace Hafiz.Application.Interfaces.Repositories;

public interface IPointsSettingsRepository
{
    Task<InstitutePointsSettings> GetOrCreateByInstituteIdAsync(Guid instituteId, CancellationToken ct = default);
    Task<InstitutePointsSettings?> GetByPublicTokenAsync(string token, CancellationToken ct = default);
    Task UpdateAsync(InstitutePointsSettings settings, CancellationToken ct = default);
    Task<List<InstitutePointsSettings>> GetAllWithAutoSeasonEnabledAsync(CancellationToken ct = default);
}

public interface IPointsRuleRepository
{
    Task<PointsRule?> GetByIdAsync(Guid id, Guid instituteId, CancellationToken ct = default);
    Task<List<PointsRule>> GetByInstituteAsync(Guid instituteId, PointsActivityCategory? category = null, bool activeOnly = false, CancellationToken ct = default);
    Task<List<PointsRule>> GetActiveApplicableRulesAsync(Guid instituteId, PointsActivityCategory category, DateTime atUtc, CancellationToken ct = default);
    Task<bool> AnyRulesExistAsync(Guid instituteId, CancellationToken ct = default);
    Task<List<PointsRule>> FindConflictingActiveRulesAsync(
        Guid instituteId,
        PointsActivityType activityType,
        string? customActivityCode,
        PointsCalculationUnit unit,
        Hafiz.Models.AssignmentStatus? requiredQuality,
        Guid? excludeRuleId,
        CancellationToken ct = default
    );
    Task AddAsync(PointsRule rule, CancellationToken ct = default);
    Task AddRangeAsync(IEnumerable<PointsRule> rules, CancellationToken ct = default);
    Task UpdateAsync(PointsRule rule, CancellationToken ct = default);
    Task<bool> SoftDeleteAsync(Guid id, Guid instituteId, Guid? deletedByUserId, CancellationToken ct = default);
}
