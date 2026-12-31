using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Hafiz.Application.Common;
using Hafiz.Application.DTO.SuperAdmin;
using Hafiz.Models;

namespace Hafiz.Application.Interfaces.Services
{
    public interface ISuperAdminUserService
    {
        Task<PagedResult<SuperAdminUserListItemDto>> GetUsersAsync(SuperAdminUserFilterDto filter);
        Task<Dictionary<UserRole, int>> GetRoleCountsAsync(Guid? instituteId = null, bool archived = false);
        Task<(int ActiveCount, int ArchivedCount)> GetStatusCountsAsync(Guid? instituteId = null, UserRole? role = null);
        Task<SuperAdminEditUserDto?> GetForEditAsync(Guid userId);
        Task<SuperAdminResetPasswordDto?> GetForPasswordResetAsync(Guid userId);
        Task<(bool Success, string Message)> UpdateUserAsync(SuperAdminEditUserDto dto);
        Task<(bool Success, string Message)> ResetPasswordAsync(Guid userId, string newPassword);
        Task<(bool Success, string Message)> CreateAdminAccountAsync(SuperAdminCreateAdminDto dto);
        Task<(bool Success, string Message)> ArchiveUserAsync(Guid userId, Guid performedByUserId);
        Task<(bool Success, string Message)> RestoreUserAsync(Guid userId);
        Task<(bool Success, string Message)> SetInstitutePrimaryManagerAsync(Guid instituteId, Guid adminUserId);
    }
}
