using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Hafiz.Application.Interfaces.Repositories;
using Hafiz.Application.Interfaces.Services;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;

namespace Hafiz.Application.Services;

public class ContactMessageService : IContactMessageService
{
    private readonly IContactMessageRepository _repository;

    public ContactMessageService(IContactMessageRepository repository)
    {
        _repository = repository;
    }

    public async Task<ContactMessage> CreateAsync(
        string referenceId,
        string name,
        string email,
        string? phone,
        string subject,
        string message,
        string? culture = null
    )
    {
        var entity = new ContactMessage
        {
            ReferenceId = referenceId,
            Name = name,
            Email = email,
            Phone = string.IsNullOrWhiteSpace(phone) ? null : phone.Trim(),
            Subject = subject,
            Message = message,
            Culture = culture,
            Status = ContactMessageStatus.New,
            CreatedAt = DateTime.UtcNow,
        };

        await _repository.AddAsync(entity);
        return entity;
    }

    public Task<ContactMessage?> GetByIdAsync(Guid id) => _repository.GetByIdAsync(id);

    public Task<List<ContactMessage>> GetAllAsync(
        ContactMessageStatus? status = null,
        string? search = null
    ) => _repository.GetAllAsync(status, search);

    public Task<List<ContactMessage>> GetRecentAsync(int count = 5) =>
        _repository.GetRecentAsync(count);

    public Task<Dictionary<ContactMessageStatus, int>> GetStatusCountsAsync() =>
        _repository.GetStatusCountsAsync();

    public Task<int> GetUnreadCountAsync() => _repository.GetUnreadCountAsync();

    public async Task<bool> UpdateStatusAsync(Guid id, ContactMessageStatus status)
    {
        var entity = await _repository.GetByIdAsync(id);
        if (entity == null)
            return false;

        entity.Status = status;
        if (status == ContactMessageStatus.Read && !entity.ReadAt.HasValue)
        {
            entity.ReadAt = DateTime.UtcNow;
        }
        else if (status == ContactMessageStatus.Replied)
        {
            entity.ReadAt ??= DateTime.UtcNow;
            entity.RepliedAt = DateTime.UtcNow;
        }

        await _repository.UpdateAsync(entity);
        return true;
    }

    public async Task<bool> UpdateAdminNotesAsync(Guid id, string? adminNotes)
    {
        var entity = await _repository.GetByIdAsync(id);
        if (entity == null)
            return false;

        entity.AdminNotes = string.IsNullOrWhiteSpace(adminNotes) ? null : adminNotes.Trim();
        await _repository.UpdateAsync(entity);
        return true;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var entity = await _repository.GetByIdAsync(id);
        if (entity == null)
            return false;

        await _repository.DeleteAsync(entity);
        return true;
    }
}
