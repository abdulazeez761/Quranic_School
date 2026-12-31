using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Hafiz.Application.Interfaces.Repositories;
using Hafiz.Data;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;
using Microsoft.EntityFrameworkCore;

namespace Hafiz.Infrastructure.Repositories;

public class ContactMessageRepository : IContactMessageRepository
{
    private readonly ApplicationDbContext _context;

    public ContactMessageRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task AddAsync(ContactMessage message)
    {
        await _context.ContactMessages.AddAsync(message);
        await _context.SaveChangesAsync();
    }

    public Task<ContactMessage?> GetByIdAsync(Guid id)
    {
        return _context.ContactMessages.FirstOrDefaultAsync(m => m.Id == id);
    }

    public async Task<List<ContactMessage>> GetAllAsync(
        ContactMessageStatus? status = null,
        string? search = null
    )
    {
        var query = _context.ContactMessages.AsNoTracking().AsQueryable();

        if (status.HasValue)
        {
            query = query.Where(m => m.Status == status.Value);
        }

        if (!string.IsNullOrWhiteSpace(search))
        {
            var term = search.Trim();
            query = query.Where(m =>
                m.Name.Contains(term)
                || m.Email.Contains(term)
                || (m.Phone != null && m.Phone.Contains(term))
                || m.ReferenceId.Contains(term)
                || m.Subject.Contains(term)
                || m.Message.Contains(term)
            );
        }

        return await query.OrderByDescending(m => m.CreatedAt).ToListAsync();
    }

    public Task<List<ContactMessage>> GetRecentAsync(int count = 5)
    {
        return _context
            .ContactMessages.AsNoTracking()
            .OrderByDescending(m => m.CreatedAt)
            .Take(count)
            .ToListAsync();
    }

    public async Task<Dictionary<ContactMessageStatus, int>> GetStatusCountsAsync()
    {
        var grouped = await _context
            .ContactMessages.AsNoTracking()
            .GroupBy(m => m.Status)
            .Select(g => new { Status = g.Key, Count = g.Count() })
            .ToListAsync();

        var result = new Dictionary<ContactMessageStatus, int>
        {
            [ContactMessageStatus.New] = 0,
            [ContactMessageStatus.Read] = 0,
            [ContactMessageStatus.Replied] = 0,
            [ContactMessageStatus.Archived] = 0,
        };

        foreach (var item in grouped)
        {
            result[item.Status] = item.Count;
        }

        return result;
    }

    public Task<int> GetUnreadCountAsync()
    {
        return _context
            .ContactMessages.AsNoTracking()
            .CountAsync(m => m.Status == ContactMessageStatus.New);
    }

    public async Task UpdateAsync(ContactMessage message)
    {
        _context.ContactMessages.Update(message);
        await _context.SaveChangesAsync();
    }

    public async Task DeleteAsync(ContactMessage message)
    {
        _context.ContactMessages.Remove(message);
        await _context.SaveChangesAsync();
    }
}
