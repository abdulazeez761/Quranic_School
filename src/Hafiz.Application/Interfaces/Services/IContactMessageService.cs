using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;

namespace Hafiz.Application.Interfaces.Services;

public interface IContactMessageService
{
    Task<ContactMessage> CreateAsync(
        string referenceId,
        string name,
        string email,
        string? phone,
        string subject,
        string message,
        string? culture = null
    );

    Task<ContactMessage?> GetByIdAsync(Guid id);
    Task<List<ContactMessage>> GetAllAsync(ContactMessageStatus? status = null, string? search = null);
    Task<List<ContactMessage>> GetRecentAsync(int count = 5);
    Task<Dictionary<ContactMessageStatus, int>> GetStatusCountsAsync();
    Task<int> GetUnreadCountAsync();
    Task<bool> UpdateStatusAsync(Guid id, ContactMessageStatus status);
    Task<bool> UpdateAdminNotesAsync(Guid id, string? adminNotes);
    Task<bool> DeleteAsync(Guid id);
}
