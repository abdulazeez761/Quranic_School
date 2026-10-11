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

public class SanadEvaluationRepository : ISanadEvaluationRepository
{
    private readonly ApplicationDbContext _context;

    public SanadEvaluationRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<SanadEvaluation?> GetByIdAsync(Guid id)
    {
        return await _context.SanadEvaluations
            .Include(e => e.ExaminerTeacher)
                .ThenInclude(t => t.TeacherInfo)
            .FirstOrDefaultAsync(e => e.Id == id);
    }

    public async Task<List<SanadEvaluation>> GetEvaluationsByTrackIdAsync(Guid trackId)
    {
        return await _context.SanadEvaluations
            .AsNoTracking()
            .Include(e => e.ExaminerTeacher)
                .ThenInclude(t => t.TeacherInfo)
            .Where(e => e.TrackId == trackId)
            .OrderByDescending(e => e.Date)
            .ToListAsync();
    }

    public async Task<SanadEvaluation?> GetLatestFinalExamAsync(Guid trackId)
    {
        return await _context.SanadEvaluations
            .Include(e => e.ExaminerTeacher)
                .ThenInclude(t => t.TeacherInfo)
            .Where(e => e.TrackId == trackId && e.Type == SanadEvaluationType.FinalExam)
            .OrderByDescending(e => e.Date)
            .FirstOrDefaultAsync();
    }

    public async Task<SanadEvaluation> AddAsync(SanadEvaluation evaluation)
    {
        await _context.SanadEvaluations.AddAsync(evaluation);
        await _context.SaveChangesAsync();
        return evaluation;
    }

    public async Task<bool> UpdateAsync(SanadEvaluation evaluation)
    {
        _context.SanadEvaluations.Update(evaluation);
        return await _context.SaveChangesAsync() > 0;
    }

    public async Task<bool> DeleteAsync(Guid id)
    {
        var eval = await _context.SanadEvaluations.FirstOrDefaultAsync(e => e.Id == id);
        if (eval == null) return false;

        _context.SanadEvaluations.Remove(eval);
        return await _context.SaveChangesAsync() > 0;
    }
}
