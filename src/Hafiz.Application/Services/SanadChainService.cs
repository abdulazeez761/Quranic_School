using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Sanad;
using Hafiz.Application.Interfaces.Services;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;
using Hafiz.Repositories.Interfaces;

namespace Hafiz.Application.Services;

/// <summary>Manages a Mujiz's own chains (أسانيد الشيخ) and their verification.</summary>
public class SanadChainService : ISanadChainService
{
    private readonly ISanadChainRepository _chainRepository;
    private readonly IQuranRiwayaRepository _riwayaRepository;

    public SanadChainService(ISanadChainRepository chainRepository, IQuranRiwayaRepository riwayaRepository)
    {
        _chainRepository = chainRepository;
        _riwayaRepository = riwayaRepository;
    }

    public async Task<SanadChainDto?> GetByIdAsync(Guid id)
    {
        var chain = await _chainRepository.GetByIdAsync(id, includeLinks: true);
        return chain == null ? null : MapToDto(chain);
    }

    public async Task<List<SanadChainDto>> GetTeacherChainsAsync(Guid teacherId, Guid instituteId)
    {
        var list = await _chainRepository.GetByTeacherIdAsync(teacherId, instituteId);
        return list.Select(MapToDto).ToList();
    }

    public async Task<List<SanadChainDto>> GetInstituteChainsAsync(Guid instituteId)
    {
        var list = await _chainRepository.GetByInstituteIdAsync(instituteId);
        return list.Select(MapToDto).ToList();
    }

    public async Task<(bool Success, string Message, Guid? ChainId)> CreateChainAsync(SanadChainDto dto, Guid instituteId)
    {
        var validation = await ValidateAsync(dto);
        if (validation != null)
            return (false, validation, null);

        var chain = new SanadChain
        {
            InstituteId = instituteId,
            TeacherId = dto.TeacherId,
            RiwayaId = dto.RiwayaId,
            TrackType = dto.TrackType,
            IjazaKind = dto.TrackType == SanadTrackType.Ijaza ? dto.IjazaKind : null,
            RecitationMode = dto.TrackType == SanadTrackType.Sanad ? RecitationMode.FromMemory : dto.RecitationMode,
            Title = string.IsNullOrWhiteSpace(dto.Title) ? "سند الشيخ" : dto.Title.Trim(),
            AttachmentUrl = dto.AttachmentUrl,
            IsVerified = false,
            CreatedAt = DateTime.UtcNow
        };

        await _chainRepository.AddAsync(chain);
        await _chainRepository.ReplaceLinksAsync(chain.Id, MapLinks(dto.Links));
        return (true, "تم حفظ السند بنجاح، وهو بانتظار التوثيق من الإدارة", chain.Id);
    }

    public async Task<(bool Success, string Message)> UpdateChainAsync(SanadChainDto dto, Guid instituteId)
    {
        var chain = await _chainRepository.GetByIdAsync(dto.Id, includeLinks: false);
        if (chain == null || chain.InstituteId != instituteId)
            return (false, "السند غير موجود");

        var validation = await ValidateAsync(dto);
        if (validation != null)
            return (false, validation);

        chain.TeacherId = dto.TeacherId;
        chain.RiwayaId = dto.RiwayaId;
        chain.TrackType = dto.TrackType;
        chain.IjazaKind = dto.TrackType == SanadTrackType.Ijaza ? dto.IjazaKind : null;
        chain.RecitationMode = dto.TrackType == SanadTrackType.Sanad ? RecitationMode.FromMemory : dto.RecitationMode;
        chain.Title = string.IsNullOrWhiteSpace(dto.Title) ? chain.Title : dto.Title.Trim();
        if (!string.IsNullOrWhiteSpace(dto.AttachmentUrl))
            chain.AttachmentUrl = dto.AttachmentUrl;

        // Any content change requires the administration to verify the chain again.
        chain.IsVerified = false;
        chain.VerifiedBy = null;
        chain.VerifiedAt = null;

        await _chainRepository.UpdateAsync(chain);
        await _chainRepository.ReplaceLinksAsync(chain.Id, MapLinks(dto.Links));
        return (true, "تم تحديث السند بنجاح، ويحتاج إلى إعادة التوثيق");
    }

    public async Task<(bool Success, string Message)> DeleteChainAsync(Guid id, Guid instituteId)
    {
        var chain = await _chainRepository.GetByIdAsync(id, includeLinks: false);
        if (chain == null || chain.InstituteId != instituteId)
            return (false, "السند غير موجود");

        // Soft delete: granted sanads keep their own snapshot, but the FK must stay valid.
        chain.IsDeleted = true;
        chain.DeletedAt = DateTime.UtcNow;
        chain.IsVerified = false;
        var ok = await _chainRepository.UpdateAsync(chain);
        return (ok, ok ? "تم حذف السند بنجاح" : "فشل حذف السند");
    }

    public async Task<(bool Success, string Message)> VerifyChainAsync(Guid chainId, bool isVerified, Guid verifiedBy, Guid instituteId)
    {
        var ok = await _chainRepository.SetVerifiedStatusAsync(chainId, isVerified, verifiedBy, instituteId);
        if (!ok)
            return (false, "السند غير موجود");
        return (true, isVerified ? "تم توثيق السند واعتماده" : "تم إلغاء توثيق السند");
    }

    public Task<SanadChain?> FindTeacherVerifiedChainAsync(Guid teacherId, Guid riwayaId, SanadTrackType trackType, IjazaKind? ijazaKind = null) =>
        _chainRepository.FindMatchingChainAsync(teacherId, riwayaId, trackType, ijazaKind);

    private async Task<string?> ValidateAsync(SanadChainDto dto)
    {
        if (dto.RiwayaId == Guid.Empty || !await _riwayaRepository.ExistsAsync(dto.RiwayaId))
            return "يرجى اختيار الرواية";
        if (dto.TrackType == SanadTrackType.Ijaza && !dto.IjazaKind.HasValue)
            return "يرجى تحديد نوع الإجازة (رواية أو إقراء)";
        if (dto.Links == null || !dto.Links.Any(l => !string.IsNullOrWhiteSpace(l.SheikhName)))
            return "يجب إدخال شيخ واحد على الأقل في سلسلة السند";
        return null;
    }

    private static List<SanadChainLink> MapLinks(IEnumerable<SanadChainLinkDto>? links) =>
        (links ?? Enumerable.Empty<SanadChainLinkDto>())
            .Where(l => !string.IsNullOrWhiteSpace(l.SheikhName))
            .OrderBy(l => l.Order)
            .Select(l => new SanadChainLink
            {
                SheikhName = l.SheikhName.Trim(),
                Title = string.IsNullOrWhiteSpace(l.Title) ? null : l.Title.Trim(),
                DeathYearHijri = l.DeathYearHijri,
                Note = string.IsNullOrWhiteSpace(l.Note) ? null : l.Note.Trim()
            })
            .ToList();

    internal static SanadChainDto MapToDto(SanadChain chain) => new()
    {
        Id = chain.Id,
        InstituteId = chain.InstituteId,
        TeacherId = chain.TeacherId,
        TeacherName = chain.Teacher?.TeacherInfo?.FullName,
        RiwayaId = chain.RiwayaId,
        RiwayaName = chain.Riwaya?.DisplayName ?? string.Empty,
        TrackType = chain.TrackType,
        RecitationMode = chain.RecitationMode,
        IjazaKind = chain.IjazaKind,
        Title = chain.Title,
        IsVerified = chain.IsVerified,
        VerifiedBy = chain.VerifiedBy,
        VerifiedByName = chain.VerifiedByUser?.FullName,
        VerifiedAt = chain.VerifiedAt,
        AttachmentUrl = chain.AttachmentUrl,
        Links = chain.Links
            .OrderBy(l => l.Order)
            .Select(l => new SanadChainLinkDto
            {
                Id = l.Id,
                Order = l.Order,
                SheikhName = l.SheikhName,
                Title = l.Title,
                DeathYearHijri = l.DeathYearHijri,
                Note = l.Note
            })
            .ToList()
    };
}

