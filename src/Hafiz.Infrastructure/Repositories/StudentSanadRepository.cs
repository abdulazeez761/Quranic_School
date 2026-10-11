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

public class StudentSanadRepository : IStudentSanadRepository
{
    private readonly ApplicationDbContext _context;

    public StudentSanadRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<StudentSanad?> GetByIdAsync(Guid id, bool includeDetails = true)
    {
        var query = _context.StudentSanads.AsQueryable();

        if (includeDetails)
        {
            query = query
                .Include(s => s.Student)
                    .ThenInclude(st => st.StudentInfo)
                .Include(s => s.Riwaya)
                .Include(s => s.MujizTeacher)
                    .ThenInclude(t => t.TeacherInfo)
                .Include(s => s.SanadChain)
                    .ThenInclude(c => c.Links.OrderBy(l => l.Order))
                .Include(s => s.Certificate)
                .Include(s => s.RevokedByUser);
        }

        return await query.FirstOrDefaultAsync(s => s.Id == id);
    }

    public async Task<List<StudentSanad>> GetByStudentIdAsync(Guid studentId, bool includeDetails = true)
    {
        var query = _context.StudentSanads
            .AsNoTracking()
            .Where(s => s.StudentId == studentId);

        if (includeDetails)
        {
            query = query
                .Include(s => s.Riwaya)
                .Include(s => s.MujizTeacher)
                    .ThenInclude(t => t.TeacherInfo)
                .Include(s => s.SanadChain)
                    .ThenInclude(c => c.Links.OrderBy(l => l.Order))
                .Include(s => s.Certificate);
        }

        return await query.OrderByDescending(s => s.GrantedAt).ToListAsync();
    }

    public async Task<List<StudentSanad>> GetByInstituteIdAsync(Guid instituteId)
    {
        return await _context.StudentSanads
            .AsNoTracking()
            .Include(s => s.Student)
                .ThenInclude(st => st.StudentInfo)
            .Include(s => s.Riwaya)
            .Include(s => s.MujizTeacher)
                .ThenInclude(t => t.TeacherInfo)
            .Include(s => s.Certificate)
            .Where(s => s.InstituteId == instituteId)
            .OrderByDescending(s => s.GrantedAt)
            .ToListAsync();
    }

    public async Task<StudentSanad?> GetByTrackIdAsync(Guid trackId)
    {
        return await _context.StudentSanads
            .Include(s => s.Certificate)
            .FirstOrDefaultAsync(s => s.TrackId == trackId);
    }

    public async Task<StudentSanad> AddAsync(StudentSanad sanad)
    {
        await _context.StudentSanads.AddAsync(sanad);
        await _context.SaveChangesAsync();
        return sanad;
    }

    public async Task<bool> UpdateAsync(StudentSanad sanad)
    {
        _context.StudentSanads.Update(sanad);
        return await _context.SaveChangesAsync() > 0;
    }

    public async Task<bool> RevokeAsync(Guid id, Guid revokedBy, string reason)
    {
        var sanad = await _context.StudentSanads.FirstOrDefaultAsync(s => s.Id == id);

        if (sanad == null) return false;

        sanad.Status = StudentSanadStatus.Revoked;
        sanad.RevokedAt = DateTime.UtcNow;
        sanad.RevokedBy = revokedBy;
        sanad.RevokeReason = reason;

        return await _context.SaveChangesAsync() > 0;
    }
}
