using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Sanad;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;

namespace Hafiz.Application.Interfaces.Services;

public interface ISanadTrackService
{
    Task<StudentSanadTrack?> GetByIdAsync(Guid id, bool includeDetails = false);
    Task<SanadTrackSummaryDto?> GetTrackSummaryAsync(Guid trackId);
    Task<SanadTrackSummaryDto?> GetActiveTrackSummaryAsync(Guid studentId, Guid? classId = null);
    Task<List<SanadTrackSummaryDto>> GetClassTracksAsync(Guid classId);
    Task<List<SanadTrackSummaryDto>> GetStudentTracksAsync(Guid studentId);
    Task<List<SanadTrackSummaryDto>> GetInstituteTracksAsync(Guid instituteId);
    Task<(bool Success, string Message, StudentSanadTrack? Track)> StartTrackAsync(StartSanadTrackDto dto, Guid teacherId, Guid instituteId);
    Task<(bool Success, string Message)> PauseTrackAsync(Guid trackId, string reason, Guid teacherId, Guid instituteId);
    Task<(bool Success, string Message)> ResumeTrackAsync(Guid trackId, Guid teacherId, Guid instituteId);
    Task<(bool Success, string Message)> WithdrawTrackAsync(Guid trackId, string reason, Guid teacherId, Guid instituteId);
    Task<(bool Success, string Message)> RecalculateProgressAsync(Guid trackId);
}
