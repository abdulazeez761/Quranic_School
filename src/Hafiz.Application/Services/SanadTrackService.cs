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

/// <summary>Lifecycle of a student's Sanad/Ijaza journey (start, pause, resume, withdraw, progress).</summary>
public class SanadTrackService : ISanadTrackService
{
    private readonly IStudentSanadTrackRepository _trackRepository;
    private readonly ISanadEvaluationRepository _evaluationRepository;
    private readonly IQuranRiwayaRepository _riwayaRepository;
    private readonly IClassRepository _classRepository;

    public SanadTrackService(
        IStudentSanadTrackRepository trackRepository,
        ISanadEvaluationRepository evaluationRepository,
        IQuranRiwayaRepository riwayaRepository,
        IClassRepository classRepository)
    {
        _trackRepository = trackRepository;
        _evaluationRepository = evaluationRepository;
        _riwayaRepository = riwayaRepository;
        _classRepository = classRepository;
    }

    public Task<StudentSanadTrack?> GetByIdAsync(Guid id, bool includeDetails = false) =>
        _trackRepository.GetByIdAsync(id, includeDetails);

    public async Task<SanadTrackSummaryDto?> GetTrackSummaryAsync(Guid trackId)
    {
        var track = await _trackRepository.GetByIdAsync(trackId, includeDetails: true);
        return track == null ? null : await ToSummaryAsync(track);
    }

    public async Task<SanadTrackSummaryDto?> GetActiveTrackSummaryAsync(Guid studentId, Guid? classId = null)
    {
        var track = await _trackRepository.GetActiveTrackAsync(studentId, classId);
        if (track == null)
        {
            // A paused track is still the "current" one for display purposes.
            var all = await _trackRepository.GetTracksByStudentIdAsync(studentId);
            track = all.FirstOrDefault(t =>
                t.Status == SanadTrackStatus.Paused && (!classId.HasValue || t.ClassId == classId.Value));
        }
        return track == null ? null : await ToSummaryAsync(track);
    }

    public async Task<List<SanadTrackSummaryDto>> GetClassTracksAsync(Guid classId)
    {
        var tracks = await _trackRepository.GetTracksByClassIdAsync(classId);
        var result = new List<SanadTrackSummaryDto>();
        foreach (var t in tracks)
            result.Add(await ToSummaryAsync(t));
        return result;
    }

    public async Task<List<SanadTrackSummaryDto>> GetStudentTracksAsync(Guid studentId)
    {
        var tracks = await _trackRepository.GetTracksByStudentIdAsync(studentId);
        var result = new List<SanadTrackSummaryDto>();
        foreach (var t in tracks)
            result.Add(await ToSummaryAsync(t));
        return result;
    }

    public async Task<List<SanadTrackSummaryDto>> GetInstituteTracksAsync(Guid instituteId)
    {
        var tracks = await _trackRepository.GetTracksByInstituteIdAsync(instituteId);
        var result = new List<SanadTrackSummaryDto>();
        foreach (var t in tracks)
            result.Add(await ToSummaryAsync(t));
        return result;
    }

    public async Task<(bool Success, string Message, StudentSanadTrack? Track)> StartTrackAsync(
        StartSanadTrackDto dto,
        Guid teacherId,
        Guid instituteId)
    {
        var cls = await _classRepository.GetById(dto.ClassId, instituteId);
        if (cls == null || cls.IsDeleted)
            return (false, "الحلقة غير موجودة", null);

        var programType = cls.StudyProgram?.Type;
        if (programType.GetWorkflow() != ClassWorkflow.Sanad)
            return (false, "هذه الحلقة ليست حلقة إسناد أو إجازة", null);

        if (!cls.Students.Any(s => s.UserId == dto.StudentId))
            return (false, "الطالب غير مسجل في هذه الحلقة", null);

        var riwayaId = dto.RiwayaId != Guid.Empty ? dto.RiwayaId : cls.DefaultRiwayaId ?? Guid.Empty;
        if (riwayaId == Guid.Empty || !await _riwayaRepository.ExistsAsync(riwayaId))
            return (false, "يرجى اختيار الرواية", null);

        // Determine track type: prefer explicit user selection from dto if specified,
        // or inherit from class study program type (Sanad vs Ijaza).
        var trackType = dto.TrackType != 0
            ? dto.TrackType
            : (programType == ProgramType.Ijaza ? SanadTrackType.Ijaza : SanadTrackType.Sanad);

        var mode = trackType == SanadTrackType.Sanad ? RecitationMode.FromMemory : dto.RecitationMode;

        // If track is Ijaza, ensure IjazaKind is set (fallback gracefully to Riwaya if not provided)
        IjazaKind? ijazaKind = trackType == SanadTrackType.Ijaza
            ? (dto.IjazaKind ?? IjazaKind.Riwaya)
            : null;

        int? fromJuz = null, toJuz = null;
        if (dto.Scope == SanadScope.Partial)
        {
            if (!dto.FromJuz.HasValue || !dto.ToJuz.HasValue || dto.FromJuz < 1 || dto.ToJuz > 30 || dto.FromJuz > dto.ToJuz)
                return (false, "نطاق الأجزاء غير صحيح", null);
            fromJuz = dto.FromJuz;
            toJuz = dto.ToJuz;
        }

        var open = await _trackRepository.GetOpenTrackAsync(dto.StudentId, riwayaId, trackType);
        if (open != null)
            return (false, "يوجد مسار مفتوح لهذا الطالب بنفس الرواية والنوع", null);

        var track = new StudentSanadTrack
        {
            InstituteId = instituteId,
            StudentId = dto.StudentId,
            ClassId = dto.ClassId,
            MujizTeacherId = teacherId,
            RiwayaId = riwayaId,
            IntendedChainId = dto.IntendedChainId,
            TrackType = trackType,
            RecitationMode = mode,
            IjazaKind = ijazaKind,
            Scope = dto.Scope,
            FromJuz = fromJuz,
            ToJuz = toJuz,
            TotalPages = CalculateTotalPages(dto.Scope, fromJuz, toJuz),
            CompletedPages = 0m,
            Status = SanadTrackStatus.Active,
            StartedAt = DateTime.UtcNow
        };

        var saved = await _trackRepository.AddAsync(track);
        return (true, "تم بدء مسار العرض بنجاح", saved);
    }

    public async Task<(bool Success, string Message)> PauseTrackAsync(Guid trackId, string reason, Guid teacherId, Guid instituteId)
    {
        var track = await _trackRepository.GetByIdAsync(trackId);
        if (track == null || track.InstituteId != instituteId)
            return (false, "المسار غير موجود");
        if (track.Status != SanadTrackStatus.Active && track.Status != SanadTrackStatus.ReadyForFinalExam)
            return (false, "لا يمكن إيقاف هذا المسار في حالته الحالية");

        var ok = await _trackRepository.UpdateStatusAsync(trackId, SanadTrackStatus.Paused, reason?.Trim());
        return (ok, ok ? "تم إيقاف المسار مؤقتاً" : "فشل إيقاف المسار");
    }

    public async Task<(bool Success, string Message)> ResumeTrackAsync(Guid trackId, Guid teacherId, Guid instituteId)
    {
        var track = await _trackRepository.GetByIdAsync(trackId);
        if (track == null || track.InstituteId != instituteId)
            return (false, "المسار غير موجود");
        if (track.Status != SanadTrackStatus.Paused)
            return (false, "المسار ليس متوقفاً");

        track.Status = SanadTrackStatus.Active;
        track.PausedReason = null;
        await _trackRepository.UpdateAsync(track);
        // Recalculation may move it straight to ReadyForFinalExam if the scope was already complete.
        await _trackRepository.RecalculateTrackProgressAsync(trackId);
        return (true, "تم استئناف المسار");
    }

    public async Task<(bool Success, string Message)> WithdrawTrackAsync(Guid trackId, string reason, Guid teacherId, Guid instituteId)
    {
        var track = await _trackRepository.GetByIdAsync(trackId);
        if (track == null || track.InstituteId != instituteId)
            return (false, "المسار غير موجود");
        if (track.Status == SanadTrackStatus.Completed || track.Status == SanadTrackStatus.Withdrawn)
            return (false, "لا يمكن سحب مسار مكتمل أو منسحب");

        track.Status = SanadTrackStatus.Withdrawn;
        track.PausedReason = string.IsNullOrWhiteSpace(reason) ? null : reason.Trim();
        track.CompletedAt = DateTime.UtcNow;
        var ok = await _trackRepository.UpdateAsync(track);
        return (ok, ok ? "تم تسجيل انسحاب الطالب من المسار" : "فشل تحديث المسار");
    }

    public async Task<(bool Success, string Message)> RecalculateProgressAsync(Guid trackId)
    {
        var ok = await _trackRepository.RecalculateTrackProgressAsync(trackId);
        return (ok, ok ? "تمت إعادة حساب التقدم" : "لا توجد تغييرات");
    }

    /// <summary>Pages for a Juz range in the standard 604-page Madani Mushaf.</summary>
    public static decimal CalculateTotalPages(SanadScope scope, int? fromJuz, int? toJuz)
    {
        if (scope != SanadScope.Partial || !fromJuz.HasValue || !toJuz.HasValue)
            return 604m;

        var start = fromJuz.Value == 1 ? 1 : 20 * (fromJuz.Value - 1) + 2;
        var end = toJuz.Value == 30 ? 604 : 20 * toJuz.Value + 1;
        return Math.Max(1, end - start + 1);
    }

    private async Task<SanadTrackSummaryDto> ToSummaryAsync(StudentSanadTrack track)
    {
        var finalExam = await _evaluationRepository.GetLatestFinalExamAsync(track.Id);
        return MapSummary(track, finalExam);
    }

    internal static SanadTrackSummaryDto MapSummary(StudentSanadTrack track, SanadEvaluation? finalExam) => new()
    {
        Id = track.Id,
        StudentId = track.StudentId,
        StudentName = track.Student?.StudentInfo?.FullName ?? string.Empty,
        ClassId = track.ClassId,
        ClassName = track.Class?.Name ?? string.Empty,
        MujizTeacherId = track.MujizTeacherId,
        MujizTeacherName = track.MujizTeacher?.TeacherInfo?.FullName ?? string.Empty,
        RiwayaId = track.RiwayaId,
        RiwayaName = track.Riwaya?.DisplayName ?? string.Empty,
        Qiraah = track.Riwaya?.Qiraah ?? string.Empty,
        TrackType = track.TrackType,
        RecitationMode = track.RecitationMode,
        IjazaKind = track.IjazaKind,
        Scope = track.Scope,
        FromJuz = track.FromJuz,
        ToJuz = track.ToJuz,
        TotalPages = track.TotalPages,
        CompletedPages = track.CompletedPages,
        LastSurah = track.LastSurah,
        LastAyah = track.LastAyah,
        Status = track.Status,
        StartedAt = track.StartedAt,
        CompletedAt = track.CompletedAt,
        HasPassedFinalExam = finalExam != null && finalExam.Passed,
        FinalExamScore = finalExam?.Score
    };
}
