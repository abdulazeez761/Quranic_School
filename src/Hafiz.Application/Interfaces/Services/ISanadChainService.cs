using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Sanad;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;

namespace Hafiz.Application.Interfaces.Services;

public interface ISanadChainService
{
    Task<SanadChainDto?> GetByIdAsync(Guid id);
    Task<List<SanadChainDto>> GetTeacherChainsAsync(Guid teacherId, Guid instituteId);
    Task<List<SanadChainDto>> GetInstituteChainsAsync(Guid instituteId);
    Task<(bool Success, string Message, Guid? ChainId)> CreateChainAsync(SanadChainDto dto, Guid instituteId);
    Task<(bool Success, string Message)> UpdateChainAsync(SanadChainDto dto, Guid instituteId);
    Task<(bool Success, string Message)> DeleteChainAsync(Guid id, Guid instituteId);
    Task<(bool Success, string Message)> VerifyChainAsync(Guid chainId, bool isVerified, Guid verifiedBy, Guid instituteId);
    Task<SanadChain?> FindTeacherVerifiedChainAsync(Guid teacherId, Guid riwayaId, SanadTrackType trackType, IjazaKind? ijazaKind = null);
}
