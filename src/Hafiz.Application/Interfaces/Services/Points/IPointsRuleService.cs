using System;
using System.Collections.Generic;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Points;
using Hafiz.Domain.Enums;

namespace Hafiz.Application.Interfaces.Services.Points;

public interface IPointsRuleValidator
{
    Task<(bool IsValid, List<string> Errors)> ValidateAsync(
        Guid instituteId,
        SavePointsRuleDto dto,
        CancellationToken ct = default
    );
}

public interface IPointsRuleService
{
    Task<List<PointsRuleDto>> GetRulesAsync(
        Guid instituteId,
        PointsActivityCategory? category = null,
        bool activeOnly = false,
        CancellationToken ct = default
    );

    Task<PointsRuleDto?> GetByIdAsync(Guid id, Guid instituteId, CancellationToken ct = default);

    Task<(bool Success, string Message, PointsRuleDto? Rule)> CreateAsync(
        Guid instituteId,
        SavePointsRuleDto dto,
        Guid createdByUserId,
        CancellationToken ct = default
    );

    Task<(bool Success, string Message, PointsRuleDto? Rule)> UpdateAsync(
        Guid instituteId,
        Guid ruleId,
        SavePointsRuleDto dto,
        Guid updatedByUserId,
        CancellationToken ct = default
    );

    Task<(bool Success, string Message, bool IsActive)> ToggleActiveAsync(
        Guid instituteId,
        Guid ruleId,
        Guid updatedByUserId,
        CancellationToken ct = default
    );

    Task<(bool Success, string Message)> DeleteAsync(
        Guid instituteId,
        Guid ruleId,
        Guid deletedByUserId,
        CancellationToken ct = default
    );

    Task SeedDefaultRulesForInstituteAsync(
        Guid instituteId,
        Guid? createdByUserId = null,
        CancellationToken ct = default
    );

    Task<int> RestoreMissingDefaultRulesAsync(
        Guid instituteId,
        Guid performedByUserId,
        CancellationToken ct = default
    );
}
