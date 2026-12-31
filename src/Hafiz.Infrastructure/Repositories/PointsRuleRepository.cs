using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.Interfaces.Repositories;
using Hafiz.Data;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;
using Hafiz.Models;
using Microsoft.EntityFrameworkCore;

namespace Hafiz.Infrastructure.Repositories;

public class PointsRuleRepository : IPointsRuleRepository
{
    private readonly ApplicationDbContext _context;

    public PointsRuleRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<PointsRule?> GetByIdAsync(
        Guid id,
        Guid instituteId,
        CancellationToken ct = default
    )
    {
        return await _context.PointsRules.FirstOrDefaultAsync(
            r => r.Id == id && r.InstituteId == instituteId,
            ct
        );
    }

    public async Task<List<PointsRule>> GetByInstituteAsync(
        Guid instituteId,
        PointsActivityCategory? category = null,
        bool activeOnly = false,
        CancellationToken ct = default
    )
    {
        var query = _context.PointsRules.AsNoTracking().Where(r => r.InstituteId == instituteId);

        if (category.HasValue)
            query = query.Where(r => r.Category == category.Value);

        if (activeOnly)
            query = query.Where(r => r.IsActive);

        return await query
            .OrderBy(r => r.Category)
            .ThenByDescending(r => r.Priority)
            .ThenBy(r => r.ActivityType)
            .ThenBy(r => r.Name)
            .ToListAsync(ct);
    }

    public async Task<List<PointsRule>> GetActiveApplicableRulesAsync(
        Guid instituteId,
        PointsActivityCategory category,
        DateTime atUtc,
        CancellationToken ct = default
    )
    {
        return await _context
            .PointsRules.AsNoTracking()
            .Where(r =>
                r.InstituteId == instituteId
                && r.Category == category
                && r.IsActive
                && (!r.EffectiveFromUtc.HasValue || r.EffectiveFromUtc.Value <= atUtc)
                && (!r.EffectiveToUtc.HasValue || r.EffectiveToUtc.Value >= atUtc)
            )
            .OrderByDescending(r => r.Priority)
            .ThenBy(r => r.CreatedAtUtc)
            .ToListAsync(ct);
    }

    public async Task<bool> AnyRulesExistAsync(Guid instituteId, CancellationToken ct = default)
    {
        return await _context
            .PointsRules.IgnoreQueryFilters()
            .AnyAsync(r => r.InstituteId == instituteId, ct);
    }

    public async Task<List<PointsRule>> FindConflictingActiveRulesAsync(
        Guid instituteId,
        PointsActivityType activityType,
        string? customActivityCode,
        PointsCalculationUnit unit,
        AssignmentStatus? requiredQuality,
        Guid? excludeRuleId,
        CancellationToken ct = default
    )
    {
        var normalizedCode = string.IsNullOrWhiteSpace(customActivityCode)
            ? null
            : customActivityCode.Trim();

        var query = _context
            .PointsRules.AsNoTracking()
            .Where(r =>
                r.InstituteId == instituteId
                && r.IsActive
                && r.ActivityType == activityType
                && r.CalculationUnit == unit
                && r.RequiredQuality == requiredQuality
                && r.CustomActivityCode == normalizedCode
            );

        if (excludeRuleId.HasValue)
            query = query.Where(r => r.Id != excludeRuleId.Value);

        return await query.ToListAsync(ct);
    }

    public async Task AddAsync(PointsRule rule, CancellationToken ct = default)
    {
        _context.PointsRules.Add(rule);
        await _context.SaveChangesAsync(ct);
    }

    public async Task AddRangeAsync(IEnumerable<PointsRule> rules, CancellationToken ct = default)
    {
        _context.PointsRules.AddRange(rules);
        await _context.SaveChangesAsync(ct);
    }

    public async Task UpdateAsync(PointsRule rule, CancellationToken ct = default)
    {
        _context.PointsRules.Update(rule);
        await _context.SaveChangesAsync(ct);
    }

    public async Task<bool> SoftDeleteAsync(
        Guid id,
        Guid instituteId,
        Guid? deletedByUserId,
        CancellationToken ct = default
    )
    {
        var rule = await _context.PointsRules.FirstOrDefaultAsync(
            r => r.Id == id && r.InstituteId == instituteId,
            ct
        );

        if (rule == null)
            return false;

        rule.IsActive = false;
        rule.DeletedBy = deletedByUserId;
        _context.PointsRules.Remove(rule); // ApplicationDbContext converts ISoftDeletable to soft-delete
        await _context.SaveChangesAsync(ct);
        return true;
    }
}
