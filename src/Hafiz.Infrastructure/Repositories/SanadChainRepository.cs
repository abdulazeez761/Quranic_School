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

public class SanadChainRepository : ISanadChainRepository
{
    private readonly ApplicationDbContext _context;

    public SanadChainRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<SanadChain?> GetByIdAsync(Guid id, bool includeLinks = true)
    {
        var query = _context.SanadChains
            .Include(c => c.Riwaya)
            .Include(c => c.Teacher)
                .ThenInclude(t => t.TeacherInfo)
            .Include(c => c.VerifiedByUser)
            .AsQueryable();

        if (includeLinks)
        {
            query = query.Include(c => c.Links.OrderBy(l => l.Order));
        }

        return await query.FirstOrDefaultAsync(c => c.Id == id);
    }

    public async Task<List<SanadChain>> GetByTeacherIdAsync(Guid teacherId, Guid instituteId)
    {
        return await _context.SanadChains
            .AsNoTracking()
            .Include(c => c.Riwaya)
            .Include(c => c.Links.OrderBy(l => l.Order))
            .Where(c => c.InstituteId == instituteId && c.TeacherId == teacherId)
            .OrderBy(c => c.Riwaya.Order)
            .ThenBy(c => c.Title)
            .ToListAsync();
    }

    public async Task<List<SanadChain>> GetByInstituteIdAsync(Guid instituteId)
    {
        return await _context.SanadChains
            .AsNoTracking()
            .Include(c => c.Riwaya)
            .Include(c => c.Teacher)
                .ThenInclude(t => t.TeacherInfo)
            .Include(c => c.Links.OrderBy(l => l.Order))
            .Where(c => c.InstituteId == instituteId)
            .OrderBy(c => c.Teacher.TeacherInfo.FirstName)
            .ThenBy(c => c.Riwaya.Order)
            .ToListAsync();
    }

    public async Task<SanadChain?> FindMatchingChainAsync(Guid teacherId, Guid riwayaId, SanadTrackType trackType, IjazaKind? ijazaKind = null)
    {
        var query = _context.SanadChains
            .Include(c => c.Links.OrderBy(l => l.Order))
            .Where(c => c.TeacherId == teacherId
                        && c.RiwayaId == riwayaId
                        && c.TrackType == trackType
                        && c.IsVerified);

        if (trackType == SanadTrackType.Ijaza && ijazaKind.HasValue)
        {
            query = query.Where(c => c.IjazaKind == ijazaKind.Value || c.IjazaKind == IjazaKind.Iqra); // Iqra includes Riwaya
        }

        return await query.FirstOrDefaultAsync();
    }

    public async Task<SanadChain> AddAsync(SanadChain chain)
    {
        await _context.SanadChains.AddAsync(chain);
        await _context.SaveChangesAsync();
        return chain;
    }

    public async Task<bool> UpdateAsync(SanadChain chain)
    {
        _context.SanadChains.Update(chain);
        return await _context.SaveChangesAsync() > 0;
    }

    public async Task<bool> DeleteAsync(Guid id, Guid instituteId)
    {
        var chain = await _context.SanadChains
            .FirstOrDefaultAsync(c => c.Id == id && c.InstituteId == instituteId);
        if (chain == null) return false;

        _context.SanadChains.Remove(chain);
        return await _context.SaveChangesAsync() > 0;
    }

    public async Task<bool> ReplaceLinksAsync(Guid chainId, List<SanadChainLink> links)
    {
        var existingLinks = await _context.SanadChainLinks
            .Where(l => l.SanadChainId == chainId)
            .ToListAsync();

        _context.SanadChainLinks.RemoveRange(existingLinks);

        for (int i = 0; i < links.Count; i++)
        {
            links[i].SanadChainId = chainId;
            links[i].Order = i + 1;
        }

        await _context.SanadChainLinks.AddRangeAsync(links);
        return await _context.SaveChangesAsync() > 0;
    }

    public async Task<bool> SetVerifiedStatusAsync(Guid chainId, bool isVerified, Guid? verifiedBy, Guid instituteId)
    {
        var chain = await _context.SanadChains
            .FirstOrDefaultAsync(c => c.Id == chainId && c.InstituteId == instituteId);
        if (chain == null) return false;

        chain.IsVerified = isVerified;
        chain.VerifiedBy = isVerified ? verifiedBy : null;
        chain.VerifiedAt = isVerified ? DateTime.UtcNow : null;

        return await _context.SaveChangesAsync() > 0;
    }
}
