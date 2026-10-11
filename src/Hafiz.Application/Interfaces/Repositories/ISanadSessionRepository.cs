using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Hafiz.Domain.Entities;

namespace Hafiz.Repositories.Interfaces;

public interface ISanadSessionRepository
{
    Task<SanadSession?> GetByIdAsync(Guid id);
    Task<SanadSession?> GetLatestCountedSessionAsync(Guid trackId, DateTime? beforeOrOn = null);
    Task<SanadSession?> GetTodaySessionAsync(Guid trackId, DateTime today);
    Task<List<SanadSession>> GetSessionsByTrackIdAsync(Guid trackId);
    Task<List<SanadSession>> GetSessionsByClassIdAndDateRangeAsync(Guid classId, DateTime? from = null, DateTime? to = null);
    Task<SanadSession> AddAsync(SanadSession session);
    Task<bool> UpdateAsync(SanadSession session);
    Task<bool> DeleteAsync(Guid id);
}
