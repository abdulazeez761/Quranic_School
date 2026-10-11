using System;
using System.Collections.Generic;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Certificate;
using Hafiz.Application.DTO.Sanad;
using Hafiz.Domain.Entities;

namespace Hafiz.Application.Interfaces.Services;

public interface IStudentSanadService
{
    Task<StudentSanadDto?> GetByIdAsync(Guid id);
    Task<StudentSanadProfileDto> GetStudentProfileAsync(Guid studentId);
    Task<List<StudentSanadDto>> GetInstituteSanadsAsync(Guid instituteId);
    Task<(bool Success, string Message, StudentSanad? Sanad, CertificateModel? Certificate)> GrantSanadAsync(
        GrantSanadDto dto,
        Guid grantorUserId,
        Guid instituteId,
        string? baseUrl = null
    );
    Task<(bool Success, string Message, StudentSanad? Sanad)> AddExternalSanadAsync(
        AddExternalSanadDto dto,
        Guid addedByUserId,
        Guid instituteId
    );
    Task<(bool Success, string Message)> RevokeSanadAsync(
        Guid sanadId,
        string reason,
        Guid revokedByUserId,
        Guid instituteId
    );
}
