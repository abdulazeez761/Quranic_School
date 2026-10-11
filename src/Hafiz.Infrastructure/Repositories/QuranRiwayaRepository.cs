using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Hafiz.Data;
using Hafiz.Domain.Entities;
using Hafiz.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Hafiz.Infrastructure.Repositories;

public class QuranRiwayaRepository : IQuranRiwayaRepository
{
    private readonly ApplicationDbContext _context;

    public QuranRiwayaRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<QuranRiwaya?> GetByIdAsync(Guid id)
    {
        return await _context.QuranRiwayas
            .FirstOrDefaultAsync(r => r.Id == id);
    }

    public async Task<List<QuranRiwaya>> GetAllAvailableAsync(Guid? instituteId = null, bool includeInactive = false)
    {
        var query = _context.QuranRiwayas.AsNoTracking().AsQueryable();

        if (instituteId.HasValue)
        {
            query = query.Where(r => r.InstituteId == null || r.InstituteId == instituteId.Value);
        }
        else
        {
            query = query.Where(r => r.InstituteId == null);
        }

        if (!includeInactive)
        {
            query = query.Where(r => r.IsActive);
        }

        return await query
            .OrderBy(r => r.Order)
            .ThenBy(r => r.DisplayName)
            .ToListAsync();
    }

    public async Task<QuranRiwaya> AddAsync(QuranRiwaya riwaya)
    {
        await _context.QuranRiwayas.AddAsync(riwaya);
        await _context.SaveChangesAsync();
        return riwaya;
    }

    public async Task<bool> UpdateAsync(QuranRiwaya riwaya)
    {
        _context.QuranRiwayas.Update(riwaya);
        return await _context.SaveChangesAsync() > 0;
    }

    public async Task<bool> DeleteAsync(Guid id, Guid? instituteId = null)
    {
        var riwaya = await _context.QuranRiwayas.FirstOrDefaultAsync(r => r.Id == id);
        if (riwaya == null) return false;

        if (instituteId.HasValue && riwaya.InstituteId != instituteId.Value)
        {
            return false; // Cannot delete other institute or global entry
        }

        _context.QuranRiwayas.Remove(riwaya);
        return await _context.SaveChangesAsync() > 0;
    }

    public async Task<bool> ExistsAsync(Guid id)
    {
        return await _context.QuranRiwayas.AnyAsync(r => r.Id == id);
    }
}
