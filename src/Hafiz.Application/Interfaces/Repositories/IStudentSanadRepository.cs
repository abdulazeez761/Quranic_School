using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Hafiz.Domain.Entities;

namespace Hafiz.Repositories.Interfaces;

public interface IStudentSanadRepository
{
    Task<StudentSanad?> GetByIdAsync(Guid id, bool includeDetails = true);
    Task<List<StudentSanad>> GetByStudentIdAsync(Guid studentId, bool includeDetails = true);
    Task<List<StudentSanad>> GetByInstituteIdAsync(Guid instituteId);
    Task<StudentSanad?> GetByTrackIdAsync(Guid trackId);
    Task<StudentSanad> AddAsync(StudentSanad sanad);
    Task<bool> UpdateAsync(StudentSanad sanad);
    Task<bool> RevokeAsync(Guid id, Guid revokedBy, string reason);
}
