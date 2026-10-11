using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Hafiz.Data;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;
using Hafiz.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Hafiz.Infrastructure.Repositories;

public class SanadSessionRepository : ISanadSessionRepository
{
    private readonly ApplicationDbContext _context;

    public SanadSessionRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<SanadSession?> GetByIdAsync(Guid id)
    {
        return await _context.SanadSessions
            .Include(s => s.Track)
            .Include(s => s.Student)
            .Include(s => s.Teacher)
            .FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task<SanadSession?> GetLatestCountedSessionAsync(Guid trackId, DateTime? beforeOrOn = null)
    {
        var query = _context.SanadSessions
            .Where(s => s.TrackId == trackId
                        && !s.IsUpcoming
                        && s.Result != SanadSessionResult.Repeat);

        if (beforeOrOn.HasValue)
        {
            var dateLimit = beforeOrOn.Value.Date.AddDays(1);
            query = query.Where(s => s.AssignedDate < dateLimit);
        }

        return await query
            .OrderByDescending(s => s.AssignedDate)
            .ThenByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync();
    }

    public async Task<SanadSession?> GetTodaySessionAsync(Guid trackId, DateTime today)
    {
        var start = today.Date;
        var end = start.AddDays(1);

        return await _context.SanadSessions
            .Where(s => s.TrackId == trackId && s.AssignedDate >= start && s.AssignedDate < end)
            .OrderByDescending(s => s.CreatedAt)
            .FirstOrDefaultAsync();
    }

    public async Task<List<SanadSession>> GetSessionsByTrackIdAsync(Guid trackId)
    {
        return await _context.SanadSessions
            .AsNoTracking()
            .Where(s => s.TrackId == trackId)
            .OrderByDescending(s => s.AssignedDate)
            .ThenByDescending(s => s.CreatedAt)
            .ToListAsync();
    }

    public async Task<List<SanadSession>> GetSessionsByClassIdAndDateRangeAsync(Guid classId, DateTime? from = null, DateTime? to = null)
    {
        var query = _context.SanadSessions
            .AsNoTracking()
            .Include(s => s.Student)
                .ThenInclude(st => st.StudentInfo)
            .Include(s => s.Track)
                .ThenInclude(t => t.Riwaya)
            .Where(s => s.ClassId == classId);

        if (from.HasValue)
        {
            query = query.Where(s => s.AssignedDate >= from.Value.Date);
        }

        if (to.HasValue)
        {
            var toExclusive = to.Value.Date.AddDays(1);
            query = query.Where(s => s.AssignedDate < toExclusive);
        }

        return await query
            .OrderByDescending(s => s.AssignedDate)
            .ThenByDescending(s => s.CreatedAt)
            .ToListAsync();
    }

    public async Task<SanadSession> AddAsync(SanadSession session)
    {
        await _context.SanadSessions.AddAsync(session);
        await _context.SaveChangesAsync();
        return session;
    }

    public async Task<bool> UpdateAsync(SanadSession session)
    {
        _context.SanadSessions.Update(session);
        return await _context.SaveChangesAsync() > 0;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var session = await _context.SanadSessions.FirstOrDefaultAsync(s => s.Id == id);
        if (session == null) return false;

        _context.SanadSessions.Remove(session);
        return await _context.SaveChangesAsync() > 0;
    }
}
