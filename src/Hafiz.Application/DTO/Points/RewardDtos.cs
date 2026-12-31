using System;
using System.ComponentModel.DataAnnotations;
using Hafiz.Domain.Enums;

namespace Hafiz.Application.DTO.Points;

public class RewardDto
{
    public Guid Id { get; set; }
    public Guid InstituteId { get; set; }
    public string Name { get; set; } = string.Empty;
    public string? Description { get; set; }
    public string? ImageUrl { get; set; }
    public decimal PointsCost { get; set; }
    public int AvailableQuantity { get; set; }
    public int TotalRedeemedCount { get; set; }
    public bool IsUnlimitedStock { get; set; }
    public bool IsActive { get; set; }
    public int DisplayOrder { get; set; }
    public DateTime CreatedAtUtc { get; set; }

    public bool IsInStock => IsUnlimitedStock || AvailableQuantity > 0;
}

public class SaveRewardDto
{
    public Guid? Id { get; set; }

    [Required(ErrorMessage = "اسم المكافأة مطلوب.")]
    [StringLength(150, MinimumLength = 2, ErrorMessage = "اسم المكافأة يجب أن يكون بين حرفين و 150 حرفاً.")]
    public string Name { get; set; } = string.Empty;

    [StringLength(1000, ErrorMessage = "الوصف لا يتجاوز 1000 حرف.")]
    public string? Description { get; set; }

    [StringLength(300)]
    public string? ImageUrl { get; set; }

    [Required(ErrorMessage = "تكلفة النقاط مطلوبة.")]
    [Range(0.01, 1000000, ErrorMessage = "تكلفة النقاط يجب أن تكون أكبر من صفر.")]
    public decimal PointsCost { get; set; }

    [Range(0, 1000000, ErrorMessage = "الكمية المتاحة لا يمكن أن تكون سالبة.")]
    public int AvailableQuantity { get; set; } = 10;

    public bool IsUnlimitedStock { get; set; } = false;

    public bool IsActive { get; set; } = true;

    public int DisplayOrder { get; set; } = 0;
}

public class RequestRedemptionDto
{
    [Required]
    public Guid RewardId { get; set; }

    [Range(1, 50, ErrorMessage = "الكمية يجب أن تكون بين 1 و 50.")]
    public int Quantity { get; set; } = 1;

    [StringLength(500)]
    public string? StudentNotes { get; set; }
}

public class RewardRedemptionDto
{
    public Guid Id { get; set; }
    public Guid InstituteId { get; set; }
    public Guid StudentId { get; set; }
    public string StudentName { get; set; } = string.Empty;
    public Guid RewardId { get; set; }
    public string RewardName { get; set; } = string.Empty;
    public string? RewardImageUrl { get; set; }
    public decimal PointsCostSnapshot { get; set; }
    public int Quantity { get; set; }
    public decimal TotalPointsDeducted { get; set; }
    public RewardRedemptionStatus Status { get; set; }
    public string? StudentNotes { get; set; }
    public string? AdminNotes { get; set; }
    public string? RejectionReason { get; set; }
    public DateTime RequestedAtUtc { get; set; }
    public DateTime? ReviewedAtUtc { get; set; }
    public string? ReviewedByName { get; set; }
    public DateTime? RedeemedAtUtc { get; set; }
    public string? FulfilledByName { get; set; }
    public DateTime? CancelledAtUtc { get; set; }
}

public class RedemptionFilterDto
{
    public Guid? StudentId { get; set; }
    public RewardRedemptionStatus? Status { get; set; }
    public int Page { get; set; } = 1;
    public int PageSize { get; set; } = 20;
}
