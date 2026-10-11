using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;

namespace Hafiz.Repositories.Interfaces;

public interface IStudentSanadTrackRepository
{
    Task<StudentSanadTrack?> GetByIdAsync(Guid id, bool includeDetails = false);
    Task<StudentSanadTrack?> GetActiveTrackAsync(Guid studentId, Guid? classId = null);
    Task<StudentSanadTrack?> GetOpenTrackAsync(Guid studentId, Guid riwayaId, SanadTrackType trackType);
    Task<List<StudentSanadTrack>> GetTracksByClassIdAsync(Guid classId);
    Task<List<StudentSanadTrack>> GetTracksByStudentIdAsync(Guid studentId);
    Task<List<StudentSanadTrack>> GetTracksByInstituteIdAsync(Guid instituteId);
    Task<StudentSanadTrack> AddAsync(StudentSanadTrack track);
    Task<bool> UpdateAsync(StudentSanadTrack track);
    Task<bool> RecalculateTrackProgressAsync(Guid trackId);
    Task<bool> UpdateStatusAsync(Guid trackId, SanadTrackStatus status, string? pausedReason = null);
}
