using System;
using System.ComponentModel.DataAnnotations;
using Hafiz.Models;

namespace Hafiz.Application.DTO.SuperAdmin
{
    public class SuperAdminUserFilterDto
    {
        public Guid? InstituteId { get; set; }
        public UserRole? Role { get; set; }
        public bool Archived { get; set; } = false;
        public string? Search { get; set; }
        public int Page { get; set; } = 1;
        public int PageSize { get; set; } = 15;
    }

    public class SuperAdminUserListItemDto
    {
        public Guid Id { get; set; }
        public string Username { get; set; } = string.Empty;
        public string FirstName { get; set; } = string.Empty;
        public string SecondName { get; set; } = string.Empty;
        public string FullName => $"{FirstName} {SecondName}".Trim();
        public string? Email { get; set; }
        public string PhoneNumber { get; set; } = string.Empty;
        public UserRole Role { get; set; }
        public Guid? InstituteId { get; set; }
        public string? InstituteName { get; set; }
        public DateTime CreatedAt { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime? DeletedAt { get; set; }
        public bool IsInstituteManager { get; set; }
    }

    public class SuperAdminEditUserDto
    {
        [Required]
        public Guid Id { get; set; }

        [Required(ErrorMessage = "اسم المستخدم مطلوب")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "اسم المستخدم يجب أن يكون بين 3 و 50 حرفاً")]
        [RegularExpression(
            @"^[a-zA-Z0-9_-]+$",
            ErrorMessage = "اسم المستخدم يمكن أن يحتوي فقط على حروف إنجليزية وأرقام وشرطات"
        )]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "الاسم الأول مطلوب")]
        [StringLength(50)]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "اسم العائلة مطلوب")]
        [StringLength(50)]
        public string SecondName { get; set; } = string.Empty;

        [Required(ErrorMessage = "رقم الهاتف مطلوب")]
        [Phone(ErrorMessage = "صيغة رقم الهاتف غير صحيحة")]
        [StringLength(20)]
        public string PhoneNumber { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة")]
        [StringLength(100)]
        public string? Email { get; set; }

        public UserRole Role { get; set; }
        public Guid? InstituteId { get; set; }
        public string? InstituteName { get; set; }
        public bool IsDeleted { get; set; }
        public DateTime CreatedAt { get; set; }

        // Optional inline password change
        [MinLength(6, ErrorMessage = "كلمة المرور يجب أن تكون 6 أحرف على الأقل")]
        [StringLength(100)]
        public string? NewPassword { get; set; }

        [Compare(nameof(NewPassword), ErrorMessage = "كلمة المرور وتأكيدها غير متطابقين")]
        public string? ConfirmNewPassword { get; set; }
    }

    public class SuperAdminResetPasswordDto
    {
        [Required]
        public Guid UserId { get; set; }

        public string Username { get; set; } = string.Empty;
        public string FullName { get; set; } = string.Empty;
        public UserRole Role { get; set; }
        public string? InstituteName { get; set; }
        public Guid? InstituteId { get; set; }

        [Required(ErrorMessage = "كلمة المرور الجديدة مطلوبة")]
        [MinLength(6, ErrorMessage = "كلمة المرور يجب أن تكون 6 أحرف على الأقل")]
        [StringLength(100)]
        public string NewPassword { get; set; } = string.Empty;

        [Required(ErrorMessage = "تأكيد كلمة المرور مطلوب")]
        [Compare(nameof(NewPassword), ErrorMessage = "كلمة المرور وتأكيدها غير متطابقين")]
        public string ConfirmPassword { get; set; } = string.Empty;
    }

    public class SuperAdminCreateAdminDto
    {
        [Required(ErrorMessage = "اسم المستخدم مطلوب")]
        [StringLength(50, MinimumLength = 3, ErrorMessage = "اسم المستخدم يجب أن يكون بين 3 و 50 حرفاً")]
        [RegularExpression(
            @"^[a-zA-Z0-9_-]+$",
            ErrorMessage = "اسم المستخدم يمكن أن يحتوي فقط على حروف إنجليزية وأرقام وشرطات"
        )]
        public string Username { get; set; } = string.Empty;

        [Required(ErrorMessage = "الاسم الأول مطلوب")]
        [StringLength(50)]
        public string FirstName { get; set; } = string.Empty;

        [Required(ErrorMessage = "اسم العائلة مطلوب")]
        [StringLength(50)]
        public string SecondName { get; set; } = string.Empty;

        [Required(ErrorMessage = "رقم الهاتف مطلوب")]
        [Phone(ErrorMessage = "صيغة رقم الهاتف غير صحيحة")]
        [StringLength(20)]
        public string PhoneNumber { get; set; } = string.Empty;

        [EmailAddress(ErrorMessage = "صيغة البريد الإلكتروني غير صحيحة")]
        [StringLength(100)]
        public string? Email { get; set; }

        [Required(ErrorMessage = "كلمة المرور مطلوبة")]
        [MinLength(6, ErrorMessage = "كلمة المرور يجب أن تكون 6 أحرف على الأقل")]
        [StringLength(100)]
        public string Password { get; set; } = string.Empty;

        [Required(ErrorMessage = "تأكيد كلمة المرور مطلوب")]
        [Compare(nameof(Password), ErrorMessage = "كلمة المرور وتأكيدها غير متطابقين")]
        public string ConfirmPassword { get; set; } = string.Empty;

        public UserRole Role { get; set; } = UserRole.Admin;

        public Guid? InstituteId { get; set; }

        public bool SetAsPrimaryManager { get; set; }
    }
}
