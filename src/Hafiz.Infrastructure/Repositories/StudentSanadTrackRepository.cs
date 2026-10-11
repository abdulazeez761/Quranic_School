using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Hafiz.Common.Helper;
using Hafiz.Data;
using Hafiz.Domain.Common;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;
using Hafiz.Models;
using Hafiz.Repositories.Interfaces;
using Microsoft.EntityFrameworkCore;

namespace Hafiz.Infrastructure.Repositories;

public class StudentSanadTrackRepository : IStudentSanadTrackRepository
{
    private readonly ApplicationDbContext _context;

    public StudentSanadTrackRepository(ApplicationDbContext context)
    {
        _context = context;
    }

    public async Task<StudentSanadTrack?> GetByIdAsync(Guid id, bool includeDetails = false)
    {
        var query = _context.StudentSanadTracks.AsQueryable();

        if (includeDetails)
        {
            query = query
                .Include(t => t.Student)
                    .ThenInclude(s => s.StudentInfo)
                .Include(t => t.Class)
                .Include(t => t.MujizTeacher)
                    .ThenInclude(m => m.TeacherInfo)
                .Include(t => t.Riwaya)
                .Include(t => t.IntendedChain)
                .Include(t => t.Sessions.OrderByDescending(s => s.AssignedDate))
                .Include(t => t.Evaluations.OrderByDescending(e => e.Date))
                .Include(t => t.ResultingSanad);
        }

        return await query.FirstOrDefaultAsync(t => t.Id == id);
    }

    public async Task<StudentSanadTrack?> GetActiveTrackAsync(Guid studentId, Guid? classId = null)
    {
        var query = _context.StudentSanadTracks
            .Include(t => t.Riwaya)
            .Include(t => t.MujizTeacher)
                .ThenInclude(m => m.TeacherInfo)
            .Where(t => t.StudentId == studentId && (t.Status == SanadTrackStatus.Active || t.Status == SanadTrackStatus.ReadyForFinalExam));

        if (classId.HasValue)
        {
            query = query.Where(t => t.ClassId == classId.Value);
        }

        return await query.OrderByDescending(t => t.StartedAt).FirstOrDefaultAsync();
    }

    public async Task<StudentSanadTrack?> GetOpenTrackAsync(Guid studentId, Guid riwayaId, SanadTrackType trackType)
    {
        return await _context.StudentSanadTracks
            .Include(t => t.Riwaya)
            .FirstOrDefaultAsync(t => t.StudentId == studentId
                                   && t.RiwayaId == riwayaId
                                   && t.TrackType == trackType
                                   && (t.Status == SanadTrackStatus.Active
                                       || t.Status == SanadTrackStatus.Paused
                                       || t.Status == SanadTrackStatus.ReadyForFinalExam));
    }

    public async Task<List<StudentSanadTrack>> GetTracksByClassIdAsync(Guid classId)
    {
        return await _context.StudentSanadTracks
            .AsNoTracking()
            .Include(t => t.Student)
                .ThenInclude(s => s.StudentInfo)
            .Include(t => t.Riwaya)
            .Include(t => t.MujizTeacher)
                .ThenInclude(m => m.TeacherInfo)
            .Where(t => t.ClassId == classId)
            .OrderBy(t => t.Student.StudentInfo.FirstName)
            .ThenBy(t => t.Student.StudentInfo.SecondName)
            .ToListAsync();
    }

    public async Task<List<StudentSanadTrack>> GetTracksByStudentIdAsync(Guid studentId)
    {
        return await _context.StudentSanadTracks
            .AsNoTracking()
            .Include(t => t.Riwaya)
            .Include(t => t.Class)
            .Include(t => t.MujizTeacher)
                .ThenInclude(m => m.TeacherInfo)
            .Where(t => t.StudentId == studentId)
            .OrderByDescending(t => t.StartedAt)
            .ToListAsync();
    }

    public async Task<List<StudentSanadTrack>> GetTracksByInstituteIdAsync(Guid instituteId)
    {
        return await _context.StudentSanadTracks
            .AsNoTracking()
            .Include(t => t.Student)
                .ThenInclude(s => s.StudentInfo)
            .Include(t => t.Riwaya)
            .Include(t => t.Class)
            .Include(t => t.MujizTeacher)
                .ThenInclude(m => m.TeacherInfo)
            .Where(t => t.InstituteId == instituteId)
            .OrderByDescending(t => t.StartedAt)
            .ToListAsync();
    }

    public async Task<StudentSanadTrack> AddAsync(StudentSanadTrack track)
    {
        await _context.StudentSanadTracks.AddAsync(track);
        await _context.SaveChangesAsync();
        return track;
    }

    public async Task<bool> UpdateAsync(StudentSanadTrack track)
    {
        _context.StudentSanadTracks.Update(track);
        return await _context.SaveChangesAsync() > 0;
    }

    public async Task<bool> RecalculateTrackProgressAsync(Guid trackId)
    {
        var track = await _context.StudentSanadTracks
            .Include(t => t.Sessions)
            .FirstOrDefaultAsync(t => t.Id == trackId);

        if (track == null) return false;

        // Counted sessions are non-upcoming and not Repeat
        var countedSessions = track.Sessions
            .Where(s => !s.IsDeleted && !s.IsUpcoming && s.Result != SanadSessionResult.Repeat)
            .OrderBy(s => s.AssignedDate)
            .ThenBy(s => s.CreatedAt)
            .ToList();

        decimal completed = 0m;
        foreach (var session in countedSessions)
        {
            decimal sessionPages = 0m;
            var unit = session.AmountUnit ?? WirdUnit.Pages;

            if (unit == WirdUnit.Pages)
            {
                if (session.Amount.HasValue && session.Amount.Value > 0)
                {
                    sessionPages = session.Amount.Value;
                }
                else if (session.FromSurah.HasValue && session.ToSurah.HasValue)
                {
                    var fromAyah = QuranPosition.ParseAyah(session.FromAyah, 1);
                    var toAyah = session.ToAyah ?? fromAyah;
                    sessionPages = QuranPosition.CalculatePagesBetween(session.FromSurah.Value, fromAyah, session.ToSurah.Value, toAyah);
                }
            }
            else if (unit == WirdUnit.Juz)
            {
                if (session.Amount.HasValue && session.Amount.Value > 0)
                {
                    sessionPages = session.Amount.Value * 20m;
                }
                else if (session.EquivalentPages.HasValue && session.EquivalentPages.Value > 0)
                {
                    sessionPages = session.EquivalentPages.Value;
                }
            }
            else if (unit == WirdUnit.Ayahs)
            {
                if (session.EquivalentPages.HasValue && session.EquivalentPages.Value > 0)
                {
                    sessionPages = session.EquivalentPages.Value;
                }
                else if (session.FromSurah.HasValue && session.ToSurah.HasValue)
                {
                    var fromAyah = QuranPosition.ParseAyah(session.FromAyah, 1);
                    var toAyah = session.ToAyah ?? fromAyah;
                    sessionPages = QuranPosition.CalculatePagesBetween(session.FromSurah.Value, fromAyah, session.ToSurah.Value, toAyah);
                }
                else if (session.Amount.HasValue && session.Amount.Value > 0)
                {
                    sessionPages = Math.Max(0.1m, Math.Round(session.Amount.Value / 15m, 2));
                }
            }

            completed += sessionPages;
        }

        // Clamp completed pages so it does not exceed total pages
        track.CompletedPages = Math.Min(track.TotalPages, completed);

        var latestSession = countedSessions.LastOrDefault();
        if (latestSession != null)
        {
            track.LastSurah = latestSession.ToSurah;
            track.LastAyah = latestSession.ToAyah;
        }

        // Auto move to ReadyForFinalExam if completed pages reached total pages
        if (track.CompletedPages >= track.TotalPages && track.Status == SanadTrackStatus.Active)
        {
            track.Status = SanadTrackStatus.ReadyForFinalExam;
        }

        return await _context.SaveChangesAsync() > 0;
    }

    public async Task<bool> UpdateStatusAsync(Guid trackId, SanadTrackStatus status, string? pausedReason = null)
    {
        var track = await _context.StudentSanadTracks.FirstOrDefaultAsync(t => t.Id == trackId);
        if (track == null) return false;

        track.Status = status;
        if (status == SanadTrackStatus.Paused)
        {
            track.PausedReason = pausedReason;
        }
        else if (status == SanadTrackStatus.Completed)
        {
            track.CompletedAt = DateTime.UtcNow;
        }

        return await _context.SaveChangesAsync() > 0;
    }
}
