using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Certificate;
using Hafiz.Application.DTO.Sanad;
using Hafiz.Application.Interfaces.Services;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;
using Hafiz.Repositories.Interfaces;

namespace Hafiz.Application.Services;

public class StudentSanadService : IStudentSanadService
{
    private readonly IStudentSanadRepository _sanadRepository;
    private readonly IStudentSanadTrackRepository _trackRepository;
    private readonly ISanadChainRepository _chainRepository;
    private readonly ISanadEvaluationRepository _evaluationRepository;
    private readonly ISanadSessionRepository _sessionRepository;
    private readonly IStudentRepository _studentRepository;
    private readonly IQuranRiwayaRepository _riwayaRepository;
    private readonly ICertificateIssuanceService _certificateIssuanceService;
    private readonly IPointsActivityDispatcher _pointsDispatcher;

    public StudentSanadService(
        IStudentSanadRepository sanadRepository,
        IStudentSanadTrackRepository trackRepository,
        ISanadChainRepository chainRepository,
        ISanadEvaluationRepository evaluationRepository,
        ISanadSessionRepository sessionRepository,
        IStudentRepository studentRepository,
        IQuranRiwayaRepository riwayaRepository,
        ICertificateIssuanceService certificateIssuanceService,
        IPointsActivityDispatcher pointsDispatcher)
    {
        _sanadRepository = sanadRepository;
        _trackRepository = trackRepository;
        _chainRepository = chainRepository;
        _evaluationRepository = evaluationRepository;
        _sessionRepository = sessionRepository;
        _studentRepository = studentRepository;
        _riwayaRepository = riwayaRepository;
        _certificateIssuanceService = certificateIssuanceService;
        _pointsDispatcher = pointsDispatcher;
    }

    public async Task<StudentSanadDto?> GetByIdAsync(Guid id)
    {
        var sanad = await _sanadRepository.GetByIdAsync(id, includeDetails: true);
        return sanad == null ? null : MapToDto(sanad);
    }

    public async Task<StudentSanadProfileDto> GetStudentProfileAsync(Guid studentId)
    {
        var student = await _studentRepository.GetByIdAsync(studentId);
        var profile = new StudentSanadProfileDto
        {
            StudentId = studentId,
            StudentName = student?.StudentInfo?.FullName ?? string.Empty
        };

        var activeTrack = await _trackRepository.GetActiveTrackAsync(studentId);
        if (activeTrack != null)
        {
            var finalExam = await _evaluationRepository.GetLatestFinalExamAsync(activeTrack.Id);
            profile.ActiveTrack = SanadTrackService.MapSummary(activeTrack, finalExam);

            var sessions = await _sessionRepository.GetSessionsByTrackIdAsync(activeTrack.Id);
            profile.RecentSessions = sessions
                .OrderByDescending(s => s.AssignedDate)
                .ThenByDescending(s => s.CreatedAt)
                .Take(15)
                .Select(MapSessionToDto)
                .ToList();
        }

        var sanads = await _sanadRepository.GetByStudentIdAsync(studentId, includeDetails: true);
        profile.GrantedSanads = sanads.Select(MapToDto).ToList();

        return profile;
    }

    public async Task<List<StudentSanadDto>> GetInstituteSanadsAsync(Guid instituteId)
    {
        var list = await _sanadRepository.GetByInstituteIdAsync(instituteId);
        return list.Select(MapToDto).ToList();
    }

    public async Task<(bool Success, string Message, StudentSanad? Sanad, CertificateModel? Certificate)> GrantSanadAsync(
        GrantSanadDto dto,
        Guid grantorUserId,
        Guid instituteId,
        string? baseUrl = null)
    {
        var track = await _trackRepository.GetByIdAsync(dto.TrackId, includeDetails: true);
        if (track == null || track.InstituteId != instituteId)
            return (false, "مسار العرض غير موجود", null, null);

        if (track.Status != SanadTrackStatus.ReadyForFinalExam && track.Status != SanadTrackStatus.Active)
            return (false, "حالة المسار الحالية لا تسمح بالمنح", null, null);

        var existingSanad = await _sanadRepository.GetByTrackIdAsync(track.Id);
        if (existingSanad != null)
            return (false, "تم منح السند لهذا المسار مسبقاً", existingSanad, null);

        // Verification of final exam
        var finalExam = await _evaluationRepository.GetLatestFinalExamAsync(track.Id);
        if (finalExam == null || !finalExam.Passed)
        {
            if (!dto.AdminOverride)
                return (false, "يشترط اجتياز الاختبار النهائي بنجاح قبل منح السند/الإجازة.", null, null);
        }

        // Verification of chain
        SanadChain? chain = null;
        if (dto.SanadChainId.HasValue)
        {
            chain = await _chainRepository.GetByIdAsync(dto.SanadChainId.Value, includeLinks: true);
        }
        else if (track.IntendedChainId.HasValue)
        {
            chain = await _chainRepository.GetByIdAsync(track.IntendedChainId.Value, includeLinks: true);
        }

        if (chain == null)
        {
            chain = await _chainRepository.FindMatchingChainAsync(
                track.MujizTeacherId,
                track.RiwayaId,
                track.TrackType,
                track.IjazaKind);
        }

        if (chain != null && !chain.IsVerified && !dto.AdminOverride)
        {
            return (false, "سند الشيخ المحدد غير موثق ومعتمد من الإدارة.", null, null);
        }

        if (chain == null && !dto.AdminOverride)
        {
            return (false, "لم يتم العثور على سند موثق للشيخ المجيز بهذه الرواية. يلزم إضافة وتوثيق سند الشيخ أولاً أو تفعيل تجاوز الإدارة.", null, null);
        }

        var mujizName = track.MujizTeacher?.TeacherInfo?.FullName ?? string.Empty;
        var chainSnapshot = SanadChainSnapshot.Build(mujizName, chain?.Links);
        var chainSnapshotJson = SanadChainSnapshot.Serialize(chainSnapshot);

        var finalScore = dto.FinalScore ?? finalExam?.Score;

        var studentSanad = new StudentSanad
        {
            InstituteId = instituteId,
            StudentId = track.StudentId,
            Source = StudentSanadSource.EarnedInSystem,
            TrackId = track.Id,
            RiwayaId = track.RiwayaId,
            TrackType = track.TrackType,
            RecitationMode = track.RecitationMode,
            IjazaKind = track.IjazaKind,
            Scope = track.Scope,
            FromJuz = track.FromJuz,
            ToJuz = track.ToJuz,
            MujizTeacherId = track.MujizTeacherId,
            SanadChainId = chain?.Id,
            ChainSnapshotJson = chainSnapshotJson,
            GrantedAt = DateTime.UtcNow,
            GrantedAtHijri = dto.GrantedAtHijri,
            GrantPlace = dto.GrantPlace,
            FinalScore = finalScore,
            Status = StudentSanadStatus.Active,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = grantorUserId
        };

        await _sanadRepository.AddAsync(studentSanad);
        await _pointsDispatcher.OnSanadGrantedAsync(studentSanad, grantorUserId);

        // Mark track as completed
        await _trackRepository.UpdateStatusAsync(track.Id, SanadTrackStatus.Completed);

        // Issue certificate if requested
        CertificateModel? certModel = null;
        if (dto.IssueCertificate)
        {
            certModel = await _certificateIssuanceService.IssueSanadCertificateAsync(
                studentSanad.Id,
                dto.CertificateTemplateId,
                grantorUserId,
                baseUrl,
                instituteId);
        }

        return (true, "تم منح السند/الإجازة للطالب وتوثيقها بنجاح", studentSanad, certModel);
    }

    public async Task<(bool Success, string Message, StudentSanad? Sanad)> AddExternalSanadAsync(
        AddExternalSanadDto dto,
        Guid addedByUserId,
        Guid instituteId)
    {
        var student = await _studentRepository.GetByIdAsync(dto.StudentId);
        if (student == null)
            return (false, "الطالب غير موجود", null);

        if (!await _riwayaRepository.ExistsAsync(dto.RiwayaId))
            return (false, "الرواية غير موجودة", null);

        if (string.IsNullOrWhiteSpace(dto.ExternalMujizName))
            return (false, "اسم الشيخ المجيز مطلوب", null);

        if (dto.Scope == SanadScope.Partial)
        {
            if (!dto.FromJuz.HasValue || !dto.ToJuz.HasValue || dto.FromJuz < 1 || dto.ToJuz > 30 || dto.FromJuz > dto.ToJuz)
                return (false, "نطاق الأجزاء غير صحيح", null);
        }

        var snapshotLinks = SanadChainSnapshot.Build(dto.ExternalMujizName, dto.Links);
        var chainSnapshotJson = SanadChainSnapshot.Serialize(snapshotLinks);

        var studentSanad = new StudentSanad
        {
            InstituteId = instituteId,
            StudentId = dto.StudentId,
            Source = StudentSanadSource.External,
            TrackId = null,
            RiwayaId = dto.RiwayaId,
            TrackType = dto.TrackType,
            RecitationMode = dto.RecitationMode,
            IjazaKind = dto.TrackType == SanadTrackType.Ijaza ? dto.IjazaKind : null,
            Scope = dto.Scope,
            FromJuz = dto.Scope == SanadScope.Partial ? dto.FromJuz : null,
            ToJuz = dto.Scope == SanadScope.Partial ? dto.ToJuz : null,
            MujizTeacherId = null,
            ExternalMujizName = dto.ExternalMujizName.Trim(),
            SanadChainId = null,
            ChainSnapshotJson = chainSnapshotJson,
            GrantedAt = dto.GrantedAt == default ? DateTime.UtcNow : dto.GrantedAt,
            GrantedAtHijri = dto.GrantedAtHijri,
            GrantPlace = dto.GrantPlace?.Trim(),
            FinalScore = dto.FinalScore,
            AttachmentUrl = dto.AttachmentUrl,
            Status = StudentSanadStatus.Active,
            CreatedAt = DateTime.UtcNow,
            CreatedBy = addedByUserId
        };

        var saved = await _sanadRepository.AddAsync(studentSanad);
        return (true, "تمت إضافة السند الخارجي بنجاح", saved);
    }

    public async Task<(bool Success, string Message)> RevokeSanadAsync(
        Guid sanadId,
        string reason,
        Guid revokedByUserId,
        Guid instituteId)
    {
        var sanad = await _sanadRepository.GetByIdAsync(sanadId, includeDetails: true);
        if (sanad == null || sanad.InstituteId != instituteId)
            return (false, "السند غير موجود");

        if (sanad.Status == StudentSanadStatus.Revoked)
            return (false, "السند ملغى مسبقاً");

        var revoked = await _sanadRepository.RevokeAsync(sanadId, revokedByUserId, reason?.Trim() ?? "تم الإلغاء");
        if (!revoked)
            return (false, "فشل في إلغاء السند");

        await _pointsDispatcher.OnSanadRevokedAsync(sanad, revokedByUserId);

        // If certificate was issued, revoke it too
        if (sanad.CertificateId.HasValue)
        {
            await _certificateIssuanceService.RevokeCertificateAsync(
                sanad.CertificateId.Value,
                reason?.Trim() ?? "تم إلغاء السند المرتبط",
                revokedByUserId,
                instituteId);
        }

        return (true, "تم إلغاء السند وسحب الشهادة المرتبطة بنجاح");
    }

    private static StudentSanadDto MapToDto(StudentSanad s) => new()
    {
        Id = s.Id,
        StudentId = s.StudentId,
        StudentName = s.Student?.StudentInfo?.FullName ?? string.Empty,
        Source = s.Source,
        TrackId = s.TrackId,
        RiwayaId = s.RiwayaId,
        RiwayaName = s.Riwaya?.DisplayName ?? string.Empty,
        TrackType = s.TrackType,
        RecitationMode = s.RecitationMode,
        IjazaKind = s.IjazaKind,
        Scope = s.Scope,
        FromJuz = s.FromJuz,
        ToJuz = s.ToJuz,
        MujizTeacherId = s.MujizTeacherId,
        MujizTeacherName = s.MujizTeacher?.TeacherInfo?.FullName,
        ExternalMujizName = s.ExternalMujizName,
        SanadChainId = s.SanadChainId,
        ChainSnapshotJson = s.ChainSnapshotJson,
        GrantedAt = s.GrantedAt,
        GrantedAtHijri = s.GrantedAtHijri,
        GrantPlace = s.GrantPlace,
        FinalScore = s.FinalScore,
        CertificateId = s.CertificateId,
        CertificateNumber = s.Certificate?.CertificateNumber,
        Status = s.Status,
        AttachmentUrl = s.AttachmentUrl
    };

    private static SanadSessionDto MapSessionToDto(SanadSession session) => new()
    {
        Id = session.Id,
        TrackId = session.TrackId,
        StudentId = session.StudentId,
        StudentName = session.Student?.StudentInfo?.FullName ?? string.Empty,
        ClassId = session.ClassId,
        ClassName = session.Class?.Name ?? string.Empty,
        TeacherId = session.TeacherId,
        TeacherName = session.Teacher?.TeacherInfo?.FullName ?? string.Empty,
        AssignedDate = session.AssignedDate,
        Amount = session.Amount,
        AmountUnit = session.AmountUnit,
        EquivalentPages = session.EquivalentPages,
        FromSurah = session.FromSurah,
        FromAyah = session.FromAyah,
        ToSurah = session.ToSurah,
        ToAyah = session.ToAyah,
        Status = session.Status,
        Note = session.Note,
        MajorMistakes = session.MajorMistakes,
        MinorMistakes = session.MinorMistakes,
        Prompts = session.Prompts,
        Result = session.Result,
        ContinuityOverrideReason = session.ContinuityOverrideReason
    };
}

