using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Sanad;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;
using Hafiz.Models;

namespace Hafiz.Application.Interfaces.Services;

public interface ISanadSessionService
{
    Task<StudentSanadContextDto> GetStudentSanadContextAsync(Guid studentId, Guid classId);
    Task<(bool Success, string Message, string? Warning, SanadSession? Session)> RecordSessionAsync(RecordSanadSessionsDto dto, Guid teacherId, Guid instituteId);
    Task<List<SanadSessionDto>> GetSessionsByTrackIdAsync(Guid trackId);
    Task<List<SanadSessionDto>> GetSessionsByClassIdAsync(Guid classId, DateTime? from = null, DateTime? to = null);
    Task<SanadSessionDto?> GetSessionByIdAsync(Guid sessionId);
    Task<(bool Success, string Message)> UpdateSessionStatusAsync(Guid sessionId, AssignmentStatus status, SanadSessionResult? result = null);
    Task<(bool Success, string Message)> UpdateSessionNoteAsync(Guid sessionId, string? note);
    Task<(bool Success, string Message)> DeleteSessionAsync(Guid sessionId, Guid teacherId, Guid instituteId);
}
