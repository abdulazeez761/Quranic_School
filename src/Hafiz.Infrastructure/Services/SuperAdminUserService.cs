using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Hafiz.Application.Common;
using Hafiz.Application.DTO.SuperAdmin;
using Hafiz.Application.Interfaces;
using Hafiz.Application.Interfaces.Services;
using Hafiz.Data;
using Hafiz.Models;
using Microsoft.EntityFrameworkCore;

namespace Hafiz.Infrastructure.Services
{
    public class SuperAdminUserService : ISuperAdminUserService
    {
        private readonly ApplicationDbContext _context;
        private readonly IPasswordHasher _passwordHasher;

        public SuperAdminUserService(ApplicationDbContext context, IPasswordHasher passwordHasher)
        {
            _context = context;
            _passwordHasher = passwordHasher;
        }

        public async Task<PagedResult<SuperAdminUserListItemDto>> GetUsersAsync(SuperAdminUserFilterDto filter)
        {
            var page = filter.Page < 1 ? 1 : filter.Page;
            var pageSize = filter.PageSize < 1 ? 15 : Math.Min(filter.PageSize, 100);

            var query = _context
                .Users.IgnoreQueryFilters()
                .AsNoTracking()
                .Include(u => u.Institute)
                .Where(u => u.IsDeleted == filter.Archived);

            if (filter.InstituteId.HasValue)
            {
                query = query.Where(u => u.InstituteId == filter.InstituteId.Value);
            }

            if (filter.Role.HasValue)
            {
                query = query.Where(u => u.Role == filter.Role.Value);
            }

            if (!string.IsNullOrWhiteSpace(filter.Search))
            {
                var term = filter.Search.Trim();
                query = query.Where(u =>
                    u.Username.Contains(term)
                    || u.FirstName.Contains(term)
                    || u.SecondName.Contains(term)
                    || (u.FirstName + " " + u.SecondName).Contains(term)
                    || u.PhoneNumber.Contains(term)
                    || (u.Email != null && u.Email.Contains(term))
                    || (u.Institute != null && u.Institute.Name.Contains(term))
                );
            }

            var totalCount = await query.CountAsync();

            var items = await query
                .OrderByDescending(u => u.CreatedAt)
                .Skip((page - 1) * pageSize)
                .Take(pageSize)
                .Select(u => new SuperAdminUserListItemDto
                {
                    Id = u.Id,
                    Username = u.Username,
                    FirstName = u.FirstName,
                    SecondName = u.SecondName,
                    Email = u.Email,
                    PhoneNumber = u.PhoneNumber,
                    Role = u.Role,
                    InstituteId = u.InstituteId,
                    InstituteName = u.Institute != null ? u.Institute.Name : null,
                    CreatedAt = u.CreatedAt,
                    IsDeleted = u.IsDeleted,
                    DeletedAt = u.DeletedAt,
                    IsInstituteManager = u.Institute != null && u.Institute.ManagerId == u.Id,
                })
                .ToListAsync();

            return new PagedResult<SuperAdminUserListItemDto>
            {
                Items = items,
                TotalCount = totalCount,
                PageNumber = page,
                PageSize = pageSize,
            };
        }

        public async Task<Dictionary<UserRole, int>> GetRoleCountsAsync(
            Guid? instituteId = null,
            bool archived = false
        )
        {
            var query = _context
                .Users.IgnoreQueryFilters()
                .AsNoTracking()
                .Where(u => u.IsDeleted == archived);

            if (instituteId.HasValue)
                query = query.Where(u => u.InstituteId == instituteId.Value);

            var grouped = await query
                .GroupBy(u => u.Role)
                .Select(g => new { Role = g.Key, Count = g.Count() })
                .ToListAsync();

            var counts = new Dictionary<UserRole, int>
            {
                [UserRole.SuperAdmin] = 0,
                [UserRole.Admin] = 0,
                [UserRole.Teacher] = 0,
                [UserRole.Student] = 0,
                [UserRole.Parent] = 0,
            };

            foreach (var row in grouped)
            {
                counts[row.Role] = row.Count;
            }

            return counts;
        }

        public async Task<(int ActiveCount, int ArchivedCount)> GetStatusCountsAsync(
            Guid? instituteId = null,
            UserRole? role = null
        )
        {
            var query = _context.Users.IgnoreQueryFilters().AsNoTracking();
            if (instituteId.HasValue)
                query = query.Where(u => u.InstituteId == instituteId.Value);
            if (role.HasValue)
                query = query.Where(u => u.Role == role.Value);

            var active = await query.CountAsync(u => !u.IsDeleted);
            var archived = await query.CountAsync(u => u.IsDeleted);
            return (active, archived);
        }

        public async Task<SuperAdminEditUserDto?> GetForEditAsync(Guid userId)
        {
            return await _context
                .Users.IgnoreQueryFilters()
                .AsNoTracking()
                .Include(u => u.Institute)
                .Where(u => u.Id == userId)
                .Select(u => new SuperAdminEditUserDto
                {
                    Id = u.Id,
                    Username = u.Username,
                    FirstName = u.FirstName,
                    SecondName = u.SecondName,
                    PhoneNumber = u.PhoneNumber,
                    Email = u.Email,
                    Role = u.Role,
                    InstituteId = u.InstituteId,
                    InstituteName = u.Institute != null ? u.Institute.Name : null,
                    IsDeleted = u.IsDeleted,
                    CreatedAt = u.CreatedAt,
                })
                .FirstOrDefaultAsync();
        }

        public async Task<SuperAdminResetPasswordDto?> GetForPasswordResetAsync(Guid userId)
        {
            return await _context
                .Users.IgnoreQueryFilters()
                .AsNoTracking()
                .Include(u => u.Institute)
                .Where(u => u.Id == userId)
                .Select(u => new SuperAdminResetPasswordDto
                {
                    UserId = u.Id,
                    Username = u.Username,
                    FullName = (u.FirstName + " " + u.SecondName).Trim(),
                    Role = u.Role,
                    InstituteId = u.InstituteId,
                    InstituteName = u.Institute != null ? u.Institute.Name : null,
                })
                .FirstOrDefaultAsync();
        }

        public async Task<(bool Success, string Message)> UpdateUserAsync(SuperAdminEditUserDto dto)
        {
            var user = await _context
                .Users.IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.Id == dto.Id);

            if (user == null)
                return (false, "لم يتم العثور على الحساب المطلوب.");

            var normalizedUsername = dto.Username.Trim();
            if (!string.Equals(user.Username, normalizedUsername, StringComparison.OrdinalIgnoreCase))
            {
                var exists = await _context
                    .Users.IgnoreQueryFilters()
                    .AnyAsync(u => u.Id != dto.Id && u.Username == normalizedUsername);
                if (exists)
                    return (false, "اسم المستخدم مستخدم بالفعل لحساب آخر.");
            }

            user.Username = normalizedUsername;
            user.FirstName = dto.FirstName.Trim();
            user.SecondName = dto.SecondName.Trim();
            user.PhoneNumber = dto.PhoneNumber.Trim();
            user.Email = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim();

            if (user.Role == UserRole.Admin && dto.InstituteId.HasValue)
            {
                var instituteExists = await _context
                    .Institutes.IgnoreQueryFilters()
                    .AnyAsync(i => i.Id == dto.InstituteId.Value);
                if (!instituteExists)
                    return (false, "المركز المختار غير موجود.");
                user.InstituteId = dto.InstituteId.Value;
            }

            if (!string.IsNullOrWhiteSpace(dto.NewPassword))
            {
                if (dto.NewPassword.Length < 6)
                    return (false, "كلمة المرور يجب أن تكون 6 أحرف على الأقل.");
                user.Password = _passwordHasher.HashPassword(dto.NewPassword);
            }

            await _context.SaveChangesAsync();
            return (true, "تم تحديث بيانات الحساب بنجاح.");
        }

        public async Task<(bool Success, string Message)> ResetPasswordAsync(
            Guid userId,
            string newPassword
        )
        {
            if (string.IsNullOrWhiteSpace(newPassword) || newPassword.Length < 6)
                return (false, "كلمة المرور الجديدة يجب أن تكون 6 أحرف على الأقل.");

            var user = await _context
                .Users.IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
                return (false, "لم يتم العثور على الحساب المطلوب.");

            user.Password = _passwordHasher.HashPassword(newPassword);
            await _context.SaveChangesAsync();

            return (true, $"تم تغيير كلمة المرور للحساب (@{user.Username}) بنجاح.");
        }

        public async Task<(bool Success, string Message)> CreateAdminAccountAsync(
            SuperAdminCreateAdminDto dto
        )
        {
            if (dto.Role != UserRole.Admin && dto.Role != UserRole.SuperAdmin)
                return (false, "الدور المختار غير مسموح به من هذه الشاشة.");

            if (dto.Role == UserRole.Admin && !dto.InstituteId.HasValue)
                return (false, "يرجى اختيار المركز القرآني لحساب مدير المركز.");

            var normalizedUsername = dto.Username.Trim();
            var usernameExists = await _context
                .Users.IgnoreQueryFilters()
                .AnyAsync(u => u.Username == normalizedUsername);
            if (usernameExists)
                return (false, "اسم المستخدم مستخدم بالفعل.");

            Domain.Entities.Institute? institute = null;
            if (dto.Role == UserRole.Admin)
            {
                institute = await _context
                    .Institutes.IgnoreQueryFilters()
                    .FirstOrDefaultAsync(i => i.Id == dto.InstituteId!.Value);
                if (institute == null)
                    return (false, "المركز المختار غير موجود.");
            }

            var user = new User
            {
                Username = normalizedUsername,
                FirstName = dto.FirstName.Trim(),
                SecondName = dto.SecondName.Trim(),
                PhoneNumber = dto.PhoneNumber.Trim(),
                Email = string.IsNullOrWhiteSpace(dto.Email) ? null : dto.Email.Trim(),
                Password = _passwordHasher.HashPassword(dto.Password),
                Role = dto.Role,
                InstituteId = dto.Role == UserRole.Admin ? dto.InstituteId : null,
                CreatedAt = DateTime.UtcNow,
            };

            _context.Users.Add(user);
            await _context.SaveChangesAsync();

            if (institute != null && (dto.SetAsPrimaryManager || institute.ManagerId == null))
            {
                institute.ManagerId = user.Id;
                await _context.SaveChangesAsync();
            }

            return (true, $"تم إنشاء الحساب (@{user.Username}) بنجاح.");
        }

        public async Task<(bool Success, string Message)> ArchiveUserAsync(
            Guid userId,
            Guid performedByUserId
        )
        {
            if (userId == performedByUserId)
                return (false, "لا يمكنك إيقاف أو أرشفة حسابك الحالي.");

            var user = await _context
                .Users.IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
                return (false, "لم يتم العثور على الحساب.");

            if (user.IsDeleted)
                return (false, "هذا الحساب مؤرشف بالفعل.");

            if (user.Role == UserRole.SuperAdmin)
            {
                var otherActiveSuperAdmins = await _context
                    .Users.IgnoreQueryFilters()
                    .CountAsync(u =>
                        u.Role == UserRole.SuperAdmin && !u.IsDeleted && u.Id != userId
                    );
                if (otherActiveSuperAdmins == 0)
                    return (false, "لا يمكن أرشفة آخر حساب مشرف عام نشط في النظام.");
            }

            var now = DateTime.UtcNow;
            user.IsDeleted = true;
            user.DeletedAt = now;
            user.DeletedBy = performedByUserId;

            await SyncRoleProfileSoftDeleteAsync(user.Id, user.Role, isDeleted: true, now, performedByUserId);
            await _context.SaveChangesAsync();

            return (true, $"تم إيقاف وأرشفة الحساب (@{user.Username}) بنجاح.");
        }

        public async Task<(bool Success, string Message)> RestoreUserAsync(Guid userId)
        {
            var user = await _context
                .Users.IgnoreQueryFilters()
                .FirstOrDefaultAsync(u => u.Id == userId);

            if (user == null)
                return (false, "لم يتم العثور على الحساب.");

            if (!user.IsDeleted)
                return (false, "هذا الحساب نشط بالفعل.");

            var now = DateTime.UtcNow;
            user.IsDeleted = false;
            user.DeletedAt = null;
            user.DeletedBy = null;

            await SyncRoleProfileSoftDeleteAsync(user.Id, user.Role, isDeleted: false, now, null);
            await _context.SaveChangesAsync();

            return (true, $"تمت استعادة وتفعيل الحساب (@{user.Username}) بنجاح.");
        }

        public async Task<(bool Success, string Message)> SetInstitutePrimaryManagerAsync(
            Guid instituteId,
            Guid adminUserId
        )
        {
            var institute = await _context
                .Institutes.IgnoreQueryFilters()
                .FirstOrDefaultAsync(i => i.Id == instituteId);
            if (institute == null)
                return (false, "المركز غير موجود.");

            var admin = await _context
                .Users.IgnoreQueryFilters()
                .FirstOrDefaultAsync(u =>
                    u.Id == adminUserId
                    && u.InstituteId == instituteId
                    && u.Role == UserRole.Admin
                    && !u.IsDeleted
                );
            if (admin == null)
                return (false, "الحساب المختار ليس مديراً نشطاً تابعاً لهذا المركز.");

            institute.ManagerId = admin.Id;
            await _context.SaveChangesAsync();
            return (true, $"تم تعيين {admin.FullName} كمدير أساسي للمركز بنجاح.");
        }

        private async Task SyncRoleProfileSoftDeleteAsync(
            Guid userId,
            UserRole role,
            bool isDeleted,
            DateTime timestamp,
            Guid? performedBy
        )
        {
            switch (role)
            {
                case UserRole.Student:
                    var student = await _context
                        .Students.IgnoreQueryFilters()
                        .FirstOrDefaultAsync(s => s.UserId == userId);
                    if (student != null)
                    {
                        student.IsDeleted = isDeleted;
                        student.DeletedAt = isDeleted ? timestamp : null;
                        student.DeletedBy = isDeleted ? performedBy : null;
                        if (!isDeleted)
                        {
                            student.RestoredAt = timestamp;
                            student.ArchiveReason = null;
                        }
                    }
                    break;

                case UserRole.Teacher:
                    var teacher = await _context
                        .Teachers.IgnoreQueryFilters()
                        .FirstOrDefaultAsync(t => t.UserId == userId);
                    if (teacher != null)
                    {
                        teacher.IsDeleted = isDeleted;
                        teacher.DeletedAt = isDeleted ? timestamp : null;
                        teacher.DeletedBy = isDeleted ? performedBy : null;
                    }
                    break;

                case UserRole.Parent:
                    var parent = await _context
                        .Parents.IgnoreQueryFilters()
                        .FirstOrDefaultAsync(p => p.UserId == userId);
                    if (parent != null)
                    {
                        parent.IsDeleted = isDeleted;
                        parent.DeletedAt = isDeleted ? timestamp : null;
                        parent.DeletedBy = isDeleted ? performedBy : null;
                    }
                    break;
            }
        }
    }
}
