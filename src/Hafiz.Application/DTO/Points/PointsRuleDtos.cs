using System;
using System.ComponentModel.DataAnnotations;
using Hafiz.Domain.Enums;
using Hafiz.Models;

namespace Hafiz.Application.DTO.Points;

public class PointsRuleDto
{
    public Guid Id { get; set; }
    public Guid InstituteId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public PointsActivityCategory Category { get; set; }
    public PointsActivityType ActivityType { get; set; }
    public string? CustomActivityCode { get; set; }
    public PointsCalculationUnit CalculationUnit { get; set; }
    public decimal PointsValue { get; set; }
    public decimal? MinimumQuantity { get; set; }
    public int? ThresholdPeriodDays { get; set; }
    public AssignmentStatus? RequiredQuality { get; set; }
    public decimal? MinimumScore { get; set; }
    public decimal? MaxPointsPerSession { get; set; }
    public decimal? MaxPointsPerDay { get; set; }
    public PointsAwardTrigger TriggerTiming { get; set; }
    public bool IsActive { get; set; }
    public DateTime? EffectiveFromUtc { get; set; }
    public DateTime? EffectiveToUtc { get; set; }
    public int Priority { get; set; }
    public DateTime CreatedAtUtc { get; set; }
    public DateTime? UpdatedAtUtc { get; set; }
}

public class SavePointsRuleDto
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "اسم القاعدة مطلوب.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "اسم القاعدة يجب أن يكون بين حرفين و 150 حرفاً.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(500, ErrorMessage = "الوصف لا يتجاوز 500 حرف.")]
    public string? Description { get; set; }

    [Required]
    public PointsActivityCategory Category { get; set; }

    [Required]
    public PointsActivityType ActivityType { get; set; }

    [StringLength(64, ErrorMessage = "رمز النشاط المخصص لا يتجاوز 64 حرفاً.")]
    public string? CustomActivityCode { get; set; }

    [Required]
    public PointsCalculationUnit CalculationUnit { get; set; } = PointsCalculationUnit.Fixed;

    [Range(-100000, 100000, ErrorMessage = "قيمة النقاط خارج النطاق المسموح.")]
    public decimal PointsValue { get; set; }

    [Range(0, 100000, ErrorMessage = "الحد الأدنى للكمية يجب أن يكون صفراً أو أكبر.")]
    public decimal? MinimumQuantity { get; set; }

    [Range(1, 365, ErrorMessage = "المدة بالأيام يجب أن تكون بين 1 و 365.")]
    public int? ThresholdPeriodDays { get; set; }

    public AssignmentStatus? RequiredQuality { get; set; }

    [Range(0, 100, ErrorMessage = "الحد الأدنى للدرجة يجب أن يكون بين 0 و 100.")]
    public decimal? MinimumScore { get; set; }

    [Range(0.01, 100000, ErrorMessage = "الحد الأقصى للنقاط لكل جلسة يجب أن يكون أكبر من 0.")]
    public decimal? MaxPointsPerSession { get; set; }

    [Range(0.01, 100000, ErrorMessage = "الحد الأقصى اليومي للنقاط يجب أن يكون أكبر من 0.")]
    public decimal? MaxPointsPerDay { get; set; }

    public PointsAwardTrigger TriggerTiming { get; set; } = PointsAwardTrigger.OnActivityCompleted;

    public bool IsActive { get; set; } = true;

    public DateTime? EffectiveFromUtc { get; set; }

    public DateTime? EffectiveToUtc { get; set; }

    public int Priority { get; set; } = 0;
}
