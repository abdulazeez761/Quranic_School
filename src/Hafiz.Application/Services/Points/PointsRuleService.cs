using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Points;
using Hafiz.Application.Interfaces.Repositories;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;

namespace Hafiz.Application.Services.Points;

public class PointsRuleService : IPointsRuleService
{
    private readonly IPointsRuleRepository _ruleRepository;
    private readonly IPointsRuleValidator _validator;
    private readonly IPointsRealtimeNotifier _realtimeNotifier;

    public PointsRuleService(
        IPointsRuleRepository ruleRepository,
        IPointsRuleValidator validator,
        IPointsRealtimeNotifier realtimeNotifier
    )
    {
        _ruleRepository = ruleRepository;
        _validator = validator;
        _realtimeNotifier = realtimeNotifier;
    }

    public async Task<List<PointsRuleDto>> GetRulesAsync(
        Guid instituteId,
        PointsActivityCategory? category = null,
        bool activeOnly = false,
        CancellationToken ct = default
    )
    {
        var rules = await _ruleRepository.GetByInstituteAsync(instituteId, category, activeOnly, ct);
        return rules.Select(MapToDto).ToList();
    }

    public async Task<PointsRuleDto?> GetByIdAsync(
        Guid id,
        Guid instituteId,
        CancellationToken ct = default
    )
    {
        var rule = await _ruleRepository.GetByIdAsync(id, instituteId, ct);
        return rule == null ? null : MapToDto(rule);
    }

    public async Task<(bool Success, string Message, PointsRuleDto? Rule)> CreateAsync(
        Guid instituteId,
        SavePointsRuleDto dto,
        Guid createdByUserId,
        CancellationToken ct = default
    )
    {
        dto.Id = null;
        var (isValid, errors) = await _validator.ValidateAsync(instituteId, dto, ct);
        if (!isValid)
            return (false, string.Join(" | ", errors), null);

        var entity = new PointsRule
        {
            Id = Guid.NewGuid(),
            InstituteId = instituteId,
            Name = dto.Name.Trim(),
            Description = dto.Description?.Trim(),
            Category = dto.Category,
            ActivityType = dto.ActivityType,
            CustomActivityCode = string.IsNullOrWhiteSpace(dto.CustomActivityCode)
                ? null
                : dto.CustomActivityCode.Trim(),
            CalculationUnit = dto.CalculationUnit,
            PointsValue = dto.PointsValue,
            MinimumQuantity = dto.MinimumQuantity,
            ThresholdPeriodDays = dto.ThresholdPeriodDays,
            RequiredQuality = dto.RequiredQuality,
            MinimumScore = dto.MinimumScore,
            MaxPointsPerSession = dto.MaxPointsPerSession,
            MaxPointsPerDay = dto.MaxPointsPerDay,
            TriggerTiming = dto.TriggerTiming,
            IsActive = dto.IsActive,
            EffectiveFromUtc = dto.EffectiveFromUtc,
            EffectiveToUtc = dto.EffectiveToUtc,
            Priority = dto.Priority,
            CreatedAtUtc = DateTime.UtcNow,
            CreatedByUserId = createdByUserId,
        };

        await _ruleRepository.AddAsync(entity, ct);
        await _realtimeNotifier.PublishInstituteUpdateAsync(
            instituteId,
            new PointsRealtimeEvent(PointsRealtimeEventType.RulesChanged),
            ct
        );
        return (true, "تم إنشاء قاعدة النقاط بنجاح.", MapToDto(entity));
    }

    public async Task<(bool Success, string Message, PointsRuleDto? Rule)> UpdateAsync(
        Guid instituteId,
        Guid ruleId,
        SavePointsRuleDto dto,
        Guid updatedByUserId,
        CancellationToken ct = default
    )
    {
        var existing = await _ruleRepository.GetByIdAsync(ruleId, instituteId, ct);
        if (existing == null)
            return (false, "تعذر العثور على قاعدة النقاط المطلوبة.", null);

        dto.Id = ruleId;
        var (isValid, errors) = await _validator.ValidateAsync(instituteId, dto, ct);
        if (!isValid)
            return (false, string.Join(" | ", errors), null);

        // Changes affect future activities ONLY; existing ledger rows store their own snapshots.
        existing.Name = dto.Name.Trim();
        existing.Description = dto.Description?.Trim();
        existing.Category = dto.Category;
        existing.ActivityType = dto.ActivityType;
        existing.CustomActivityCode = string.IsNullOrWhiteSpace(dto.CustomActivityCode)
            ? null
            : dto.CustomActivityCode.Trim();
        existing.CalculationUnit = dto.CalculationUnit;
        existing.PointsValue = dto.PointsValue;
        existing.MinimumQuantity = dto.MinimumQuantity;
        existing.ThresholdPeriodDays = dto.ThresholdPeriodDays;
        existing.RequiredQuality = dto.RequiredQuality;
        existing.MinimumScore = dto.MinimumScore;
        existing.MaxPointsPerSession = dto.MaxPointsPerSession;
        existing.MaxPointsPerDay = dto.MaxPointsPerDay;
        existing.TriggerTiming = dto.TriggerTiming;
        existing.IsActive = dto.IsActive;
        existing.EffectiveFromUtc = dto.EffectiveFromUtc;
        existing.EffectiveToUtc = dto.EffectiveToUtc;
        existing.Priority = dto.Priority;
        existing.UpdatedAtUtc = DateTime.UtcNow;
        existing.UpdatedByUserId = updatedByUserId;

        await _ruleRepository.UpdateAsync(existing, ct);
        await _realtimeNotifier.PublishInstituteUpdateAsync(
            instituteId,
            new PointsRealtimeEvent(PointsRealtimeEventType.RulesChanged),
            ct
        );
        return (true, "تم تحديث قاعدة النقاط بنجاح (تُطبَّق على الأنشطة المستقبلية فقط).", MapToDto(existing));
    }

    public async Task<(bool Success, string Message, bool IsActive)> ToggleActiveAsync(
        Guid instituteId,
        Guid ruleId,
        Guid updatedByUserId,
        CancellationToken ct = default
    )
    {
        var rule = await _ruleRepository.GetByIdAsync(ruleId, instituteId, ct);
        if (rule == null)
            return (false, "تعذر العثور على قاعدة النقاط المطلوبة.", false);

        var targetState = !rule.IsActive;
        if (targetState)
        {
            // Validate no conflict before re-activating
            var checkDto = MapToSaveDto(rule);
            checkDto.IsActive = true;
            var (isValid, errors) = await _validator.ValidateAsync(instituteId, checkDto, ct);
            if (!isValid)
                return (false, string.Join(" | ", errors), rule.IsActive);
        }

        rule.IsActive = targetState;
        rule.UpdatedAtUtc = DateTime.UtcNow;
        rule.UpdatedByUserId = updatedByUserId;

        await _ruleRepository.UpdateAsync(rule, ct);
        await _realtimeNotifier.PublishInstituteUpdateAsync(
            instituteId,
            new PointsRealtimeEvent(PointsRealtimeEventType.RulesChanged),
            ct
        );
        return (
            true,
            rule.IsActive ? "تم تفعيل القاعدة بنجاح." : "تم إيقاف القاعدة بنجاح.",
            rule.IsActive
        );
    }

    public async Task<(bool Success, string Message)> DeleteAsync(
        Guid instituteId,
        Guid ruleId,
        Guid deletedByUserId,
        CancellationToken ct = default
    )
    {
        var deleted = await _ruleRepository.SoftDeleteAsync(ruleId, instituteId, deletedByUserId, ct);
        if (deleted)
        {
            await _realtimeNotifier.PublishInstituteUpdateAsync(
                instituteId,
                new PointsRealtimeEvent(PointsRealtimeEventType.RulesChanged),
                ct
            );
        }
        return deleted
            ? (true, "تم حذف القاعدة بنجاح مع الحفاظ على سجل الحركات التاريخية.")
            : (false, "تعذر العثور على قاعدة النقاط المطلوبة.");
    }

    public async Task SeedDefaultRulesForInstituteAsync(
        Guid instituteId,
        Guid? createdByUserId = null,
        CancellationToken ct = default
    )
    {
        if (await _ruleRepository.AnyRulesExistAsync(instituteId, ct))
            return;

        var defaults = DefaultPointsRulesFactory.CreateDefaults(instituteId, createdByUserId);
        await _ruleRepository.AddRangeAsync(defaults, ct);
    }

    public async Task<int> RestoreMissingDefaultRulesAsync(
        Guid instituteId,
        Guid performedByUserId,
        CancellationToken ct = default
    )
    {
        var existing = await _ruleRepository.GetByInstituteAsync(instituteId, null, false, ct);
        var defaults = DefaultPointsRulesFactory.CreateDefaults(instituteId, performedByUserId);

        var toAdd = defaults
            .Where(d =>
                !existing.Any(e =>
                    e.ActivityType == d.ActivityType
                    && e.CalculationUnit == d.CalculationUnit
                    && e.RequiredQuality == d.RequiredQuality
                    && string.Equals(
                        e.CustomActivityCode,
                        d.CustomActivityCode,
                        StringComparison.OrdinalIgnoreCase
                    )
                )
            )
            .ToList();

        if (toAdd.Count > 0)
        {
            await _ruleRepository.AddRangeAsync(toAdd, ct);
            await _realtimeNotifier.PublishInstituteUpdateAsync(
                instituteId,
                new PointsRealtimeEvent(PointsRealtimeEventType.RulesChanged),
                ct
            );
        }

        return toAdd.Count;
    }

    private static PointsRuleDto MapToDto(PointsRule r) =>
        new()
        {
            Id = r.Id,
            InstituteId = r.InstituteId,
            Name = r.Name,
            Description = r.Description,
            Category = r.Category,
            ActivityType = r.ActivityType,
            CustomActivityCode = r.CustomActivityCode,
            CalculationUnit = r.CalculationUnit,
            PointsValue = r.PointsValue,
            MinimumQuantity = r.MinimumQuantity,
            ThresholdPeriodDays = r.ThresholdPeriodDays,
            RequiredQuality = r.RequiredQuality,
            MinimumScore = r.MinimumScore,
            MaxPointsPerSession = r.MaxPointsPerSession,
            MaxPointsPerDay = r.MaxPointsPerDay,
            TriggerTiming = r.TriggerTiming,
            IsActive = r.IsActive,
            EffectiveFromUtc = r.EffectiveFromUtc,
            EffectiveToUtc = r.EffectiveToUtc,
            Priority = r.Priority,
            CreatedAtUtc = r.CreatedAtUtc,
            UpdatedAtUtc = r.UpdatedAtUtc,
        };

    private static SavePointsRuleDto MapToSaveDto(PointsRule r) =>
        new()
        {
            Id = r.Id,
            Name = r.Name,
            Description = r.Description,
            Category = r.Category,
            ActivityType = r.ActivityType,
            CustomActivityCode = r.CustomActivityCode,
            CalculationUnit = r.CalculationUnit,
            PointsValue = r.PointsValue,
            MinimumQuantity = r.MinimumQuantity,
            ThresholdPeriodDays = r.ThresholdPeriodDays,
            RequiredQuality = r.RequiredQuality,
            MinimumScore = r.MinimumScore,
            MaxPointsPerSession = r.MaxPointsPerSession,
            MaxPointsPerDay = r.MaxPointsPerDay,
            TriggerTiming = r.TriggerTiming,
            IsActive = r.IsActive,
            EffectiveFromUtc = r.EffectiveFromUtc,
            EffectiveToUtc = r.EffectiveToUtc,
            Priority = r.Priority,
        };
}
