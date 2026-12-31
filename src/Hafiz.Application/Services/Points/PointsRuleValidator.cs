using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Points;
using Hafiz.Application.Interfaces.Repositories;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Domain.Enums;

namespace Hafiz.Application.Services.Points;

public class PointsRuleValidator : IPointsRuleValidator
{
    private readonly IPointsRuleRepository _ruleRepository;

    public PointsRuleValidator(IPointsRuleRepository ruleRepository)
    {
        _ruleRepository = ruleRepository;
    }

    public async Task<(bool IsValid, List<string> Errors)> ValidateAsync(
        Guid instituteId,
        SavePointsRuleDto dto,
        CancellationToken ct = default
    )
    {
        var errors = new List<string>();

        if (string.IsNullOrWhiteSpace(dto.Name) || dto.Name.Trim().Length < 2)
            errors.Add("اسم القاعدة مطلوب ويجب أن لا يقل عن حرفين.");

        if (
            dto.EffectiveFromUtc.HasValue
            && dto.EffectiveToUtc.HasValue
            && dto.EffectiveToUtc.Value < dto.EffectiveFromUtc.Value
        )
        {
            errors.Add("تاريخ انتهاء سريان القاعدة يجب أن يكون بعد تاريخ البداية.");
        }

        if (dto.MinimumQuantity.HasValue && dto.MinimumQuantity.Value < 0)
            errors.Add("الحد الأدنى للكمية لا يمكن أن يكون سالباً.");

        if (dto.MaxPointsPerSession.HasValue && dto.MaxPointsPerSession.Value <= 0)
            errors.Add("الحد الأقصى للنقاط في الجلسة يجب أن يكون أكبر من صفر.");

        if (dto.MaxPointsPerDay.HasValue && dto.MaxPointsPerDay.Value <= 0)
            errors.Add("الحد الأقصى اليومي للنقاط يجب أن يكون أكبر من صفر.");

        if (
            dto.MaxPointsPerSession.HasValue
            && dto.MaxPointsPerDay.HasValue
            && dto.MaxPointsPerDay.Value < dto.MaxPointsPerSession.Value
        )
        {
            errors.Add("الحد الأقصى اليومي لا يمكن أن يكون أقل من الحد الأقصى للجلسة الواحدة.");
        }

        if (
            dto.ActivityType == PointsActivityType.CustomActivity
            && string.IsNullOrWhiteSpace(dto.CustomActivityCode)
        )
        {
            errors.Add("يجب تحديد رمز فريد للنشاط المخصص عند إنشاء قاعدة نشاط مخصص.");
        }

        if (
            dto.ActivityType
                is PointsActivityType.QuranMemorizationQualityBonus
                    or PointsActivityType.QuranRevisionQualityBonus
            && (!dto.RequiredQuality.HasValue || dto.RequiredQuality.Value == Hafiz.Models.AssignmentStatus.notSet)
        )
        {
            errors.Add("يجب تحديد مستوى التقييم المطلوب لقواعد مكافأة الجودة.");
        }

        if (
            dto.ActivityType
                is PointsActivityType.AttendanceFullWeekBonus
                    or PointsActivityType.AttendanceConsecutiveStreakBonus
            && (!dto.MinimumQuantity.HasValue || dto.MinimumQuantity.Value < 2)
        )
        {
            errors.Add("يجب تحديد عدد الجلسات المتتالية المطلوبة (2 على الأقل) لمكافأة المواظبة.");
        }

        if (
            dto.ActivityType == PointsActivityType.AttendanceUnexcusedAbsence
            && dto.PointsValue > 0
        )
        {
            errors.Add("قاعدة الغياب بدون عذر يجب أن تكون صفراً أو قيمة سالبة للخصم.");
        }

        if (!IsCategoryCompatible(dto.Category, dto.ActivityType))
        {
            errors.Add("نوع النشاط المحدد لا يتوافق مع فئة النشاط المختارة.");
        }

        // Check conflicting overlapping active rules
        if (dto.IsActive)
        {
            var conflicting = await _ruleRepository.FindConflictingActiveRulesAsync(
                instituteId,
                dto.ActivityType,
                dto.CustomActivityCode,
                dto.CalculationUnit,
                dto.RequiredQuality,
                dto.Id,
                ct
            );

            bool hasDateOverlap = conflicting.Any(existing =>
                DatesOverlap(
                    existing.EffectiveFromUtc,
                    existing.EffectiveToUtc,
                    dto.EffectiveFromUtc,
                    dto.EffectiveToUtc
                )
            );

            if (hasDateOverlap)
            {
                errors.Add(
                    "توجد قاعدة مفعّلة أخرى مطابقة لنفس نوع النشاط والوحدة وشرط التقييم في نفس فترة السريان. عطّل القاعدة القديمة أو حدّد فترات سريان غير متداخلة."
                );
            }
        }

        return (errors.Count == 0, errors);
    }

    private static bool DatesOverlap(
        DateTime? aStart,
        DateTime? aEnd,
        DateTime? bStart,
        DateTime? bEnd
    )
    {
        var startA = aStart ?? DateTime.MinValue;
        var endA = aEnd ?? DateTime.MaxValue;
        var startB = bStart ?? DateTime.MinValue;
        var endB = bEnd ?? DateTime.MaxValue;

        return startA <= endB && startB <= endA;
    }

    private static bool IsCategoryCompatible(
        PointsActivityCategory category,
        PointsActivityType type
    ) =>
        (category, (int)type) switch
        {
            (PointsActivityCategory.Attendance, >= 100 and < 200) => true,
            (PointsActivityCategory.Memorization, >= 200 and < 300) => true,
            (PointsActivityCategory.Revision, >= 300 and < 350) => true,
            (PointsActivityCategory.Tajwid, >= 350 and < 400) => true,
            (PointsActivityCategory.ScientificProgram, >= 400 and < 500) => true,
            (PointsActivityCategory.Sanad, >= 500 and < 600) => true,
            (PointsActivityCategory.Competition, >= 600 and < 700) => true,
            (PointsActivityCategory.CustomActivity, >= 700 and < 800) => true,
            _ => false,
        };
}
