using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;

namespace Hafiz.Application.Interfaces.Repositories;

public interface IContactMessageRepository
{
    Task AddAsync(ContactMessage message);
    Task<ContactMessage?> GetByIdAsync(Guid id);
    Task<List<ContactMessage>> GetAllAsync(ContactMessageStatus? status = null, string? search = null);
    Task<List<ContactMessage>> GetRecentAsync(int count = 5);
    Task<Dictionary<ContactMessageStatus, int>> GetStatusCountsAsync();
    Task<int> GetUnreadCountAsync();
    Task UpdateAsync(ContactMessage message);
    Task DeleteAsync(ContactMessage message);
}
