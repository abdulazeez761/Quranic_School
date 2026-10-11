using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;

namespace Hafiz.Repositories.Interfaces;

public interface ISanadChainRepository
{
    Task<SanadChain?> GetByIdAsync(Guid id, bool includeLinks = true);
    Task<List<SanadChain>> GetByTeacherIdAsync(Guid teacherId, Guid instituteId);
    Task<List<SanadChain>> GetByInstituteIdAsync(Guid instituteId);
    Task<SanadChain?> FindMatchingChainAsync(Guid teacherId, Guid riwayaId, SanadTrackType trackType, IjazaKind? ijazaKind = null);
    Task<SanadChain> AddAsync(SanadChain chain);
    Task<bool> UpdateAsync(SanadChain chain);
    Task<bool> DeleteAsync(Guid id, Guid instituteId);
    Task<bool> ReplaceLinksAsync(Guid chainId, List<SanadChainLink> links);
    Task<bool> SetVerifiedStatusAsync(Guid chainId, bool isVerified, Guid? verifiedBy, Guid instituteId);
}
