using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Sanad;
using Hafiz.Application.DTO.StudentWird;
using Hafiz.Application.Interfaces.Services;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Application.Mappers;
using Hafiz.Common.Helper;
using Hafiz.Domain.Common;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;
using Hafiz.Models;
using Hafiz.Repositories.Interfaces;
using Hafiz.Services.Interfaces;

namespace Hafiz.Application.Services;

public class SanadSessionService : ISanadSessionService
{
    private readonly ISanadSessionRepository _sessionRepository;
    private readonly IStudentSanadTrackRepository _trackRepository;
    private readonly IStudentRepository _studentRepository;
    private readonly IStudentRoutinePlanService _planService;
    private readonly ISanadEvaluationRepository _evaluationRepository;
    private readonly IStudentAttendanceService _studentAttendanceService;
    private readonly IPointsActivityDispatcher _pointsDispatcher;

    public SanadSessionService(
        ISanadSessionRepository sessionRepository,
        IStudentSanadTrackRepository trackRepository,
        IStudentRepository studentRepository,
        IStudentRoutinePlanService planService,
        ISanadEvaluationRepository evaluationRepository,
        IStudentAttendanceService studentAttendanceService,
        IPointsActivityDispatcher pointsDispatcher)
    {
        _sessionRepository = sessionRepository;
        _trackRepository = trackRepository;
        _studentRepository = studentRepository;
        _planService = planService;
        _evaluationRepository = evaluationRepository;
        _studentAttendanceService = studentAttendanceService;
        _pointsDispatcher = pointsDispatcher;
    }

    public async Task<StudentSanadContextDto> GetStudentSanadContextAsync(Guid studentId, Guid classId)
    {
        var student = await _studentRepository.GetByIdAsync(studentId);
        if (student == null)
            return StudentSanadContextDto.Fail("الطالب غير موجود");

        var studentSummary = StudentWirdMapper.MapStudentSummary(student);
        var plan = await _planService.GetPlanByStudentIdAsync(studentId);

        var track = await _trackRepository.GetActiveTrackAsync(studentId, classId);
        SanadTrackSummaryDto? trackSummary = null;
        SanadSession? lastSession = null;
        SanadSession? todaySession = null;

        if (track != null)
        {
            var finalExam = await _evaluationRepository.GetLatestFinalExamAsync(track.Id);
            trackSummary = new SanadTrackSummaryDto
            {
                Id = track.Id,
                StudentId = track.StudentId,
                StudentName = studentSummary.Name,
                ClassId = track.ClassId,
                ClassName = track.Class?.Name ?? string.Empty,
                MujizTeacherId = track.MujizTeacherId,
                MujizTeacherName = $"{track.MujizTeacher?.TeacherInfo?.FirstName} {track.MujizTeacher?.TeacherInfo?.SecondName}".Trim(),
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

            var today = DateTime.Today;
            lastSession = await _sessionRepository.GetLatestCountedSessionAsync(track.Id, today.AddDays(-1));
            todaySession = await _sessionRepository.GetTodaySessionAsync(track.Id, today);
        }

        var lastWirds = new LastWirdsDto
        {
            Sanad = StudentWirdMapper.MapLastWirdItem(lastSession)
        };

        var todayWirds = new TodayWirdsDto
        {
            Sanad = StudentWirdMapper.MapTodayWirdItem(todaySession)
        };

        SanadSessionExtrasDto? todayExtras = null;
        if (todaySession != null)
        {
            todayExtras = new SanadSessionExtrasDto
            {
                SessionId = todaySession.Id,
                MajorMistakes = todaySession.MajorMistakes,
                MinorMistakes = todaySession.MinorMistakes,
                Prompts = todaySession.Prompts,
                Result = todaySession.Result,
                ContinuityOverrideReason = todaySession.ContinuityOverrideReason
            };
        }

        return StudentSanadContextDto.Ok(studentSummary, plan, lastWirds, todayWirds, trackSummary, todayExtras);
    }

    public async Task<(bool Success, string Message, string? Warning, SanadSession? Session)> RecordSessionAsync(
        RecordSanadSessionsDto dto,
        Guid teacherId,
        Guid instituteId)
    {
        dto.Normalize();

        var track = await _trackRepository.GetActiveTrackAsync(dto.StudentId, dto.ClassId);
        if (track == null)
            return (false, "لا يوجد مسار إسناد/إجازة نشط لهذا الطالب في هذه الحلقة. يرجى بدء المسار أولاً.", null, null);

        if (track.Status != SanadTrackStatus.Active && track.Status != SanadTrackStatus.ReadyForFinalExam)
            return (false, "المسار متوقف حالياً ولا يمكن رصد جلسات جديدة له.", null, null);

        // Normalize unit calculations (Pages, Juz, Ayahs)
        var unit = dto.AmountUnit ?? WirdUnit.Pages;
        if (unit == WirdUnit.Ayahs)
        {
            if (!dto.EquivalentPages.HasValue || dto.EquivalentPages.Value <= 0)
            {
                if (dto.FromSurah.HasValue && dto.ToSurah.HasValue)
                {
                    var fromAyah = QuranPosition.ParseAyah(dto.FromAyah, 1);
                    var toAyah = dto.ToAyah ?? fromAyah;
                    dto.EquivalentPages = QuranPosition.CalculatePagesBetween(dto.FromSurah.Value, fromAyah, dto.ToSurah.Value, toAyah);
                }
                else if (dto.Amount.HasValue && dto.Amount.Value > 0)
                {
                    dto.EquivalentPages = Math.Max(0.1m, Math.Round(dto.Amount.Value / 15m, 2));
                }
            }
        }
        else if (unit == WirdUnit.Pages)
        {
            if (!dto.Amount.HasValue || dto.Amount.Value <= 0)
            {
                if (dto.FromSurah.HasValue && dto.ToSurah.HasValue)
                {
                    var fromAyah = QuranPosition.ParseAyah(dto.FromAyah, 1);
                    var toAyah = dto.ToAyah ?? fromAyah;
                    dto.Amount = QuranPosition.CalculatePagesBetween(dto.FromSurah.Value, fromAyah, dto.ToSurah.Value, toAyah);
                }
            }
        }
        else if (unit == WirdUnit.Juz)
        {
            if (!dto.EquivalentPages.HasValue || dto.EquivalentPages.Value <= 0)
            {
                dto.EquivalentPages = (dto.Amount ?? 1m) * 20m;
            }
        }

        string? warning = null;

        // Continuity check
        if (track.LastSurah.HasValue && track.LastAyah.HasValue && dto.FromSurah.HasValue)
        {
            var fromAyahNum = QuranPosition.ParseAyah(dto.FromAyah, 1);
            var (expectedSurah, expectedAyah) = QuranPosition.Next(track.LastSurah.Value, track.LastAyah.Value);

            bool isContinuous = (dto.FromSurah.Value == expectedSurah && fromAyahNum == expectedAyah);
            if (!isContinuous)
            {
                var surahNameArabic = Formatting.GetArabicSurahName(expectedSurah);
                if (track.TrackType == SanadTrackType.Sanad && string.IsNullOrWhiteSpace(dto.ContinuityOverrideReason))
                {
                    return (false, $"يوجد انقطاع في التسميع؛ المقدار المتوقع يبدأ من سورة {surahNameArabic} آية {expectedAyah}. يرجى ذكر سبب التجاوز أو التخطي في خانة تبرير الانقطاع.", null, null);
                }
                else
                {
                    warning = $"تنبيه: بداية التسميع تختلف عن المتوقع (سورة {surahNameArabic} آية {expectedAyah}).";
                }
            }
        }

        SanadSession sessionToSave;
        bool isNewSession = !(dto.SessionId.HasValue && dto.SessionId.Value != Guid.Empty);
        if (!isNewSession)
        {
            var existing = await _sessionRepository.GetByIdAsync(dto.SessionId.Value);
            if (existing == null || existing.TrackId != track.Id)
            {
                return (false, "تعذر العثور على الجلسة المحددة لتعديلها.", null, null);
            }

            existing.AssignedDate = dto.AssignedDate;
            existing.Amount = dto.Amount;
            existing.AmountUnit = dto.AmountUnit;
            existing.EquivalentPages = dto.EquivalentPages;
            existing.FromSurah = dto.FromSurah;
            existing.FromAyah = dto.FromAyah;
            existing.ToSurah = dto.ToSurah;
            existing.ToAyah = dto.ToAyah;
            existing.Status = dto.Status;
            existing.Note = dto.Note;
            existing.IsUpcoming = dto.IsUpcoming;
            existing.MajorMistakes = dto.MajorMistakes;
            existing.MinorMistakes = dto.MinorMistakes;
            existing.Prompts = dto.Prompts;
            existing.Result = dto.Result;
            existing.ContinuityOverrideReason = dto.ContinuityOverrideReason;
            existing.TeacherId = teacherId;

            await _sessionRepository.UpdateAsync(existing);
            sessionToSave = existing;
        }
        else
        {
            sessionToSave = new SanadSession
            {
                TrackId = track.Id,
                StudentId = dto.StudentId,
                ClassId = dto.ClassId,
                TeacherId = teacherId,
                AssignedDate = dto.AssignedDate,
                Amount = dto.Amount,
                AmountUnit = dto.AmountUnit,
                EquivalentPages = dto.EquivalentPages,
                FromSurah = dto.FromSurah,
                FromAyah = dto.FromAyah,
                ToSurah = dto.ToSurah,
                ToAyah = dto.ToAyah,
                Status = dto.Status,
                Note = dto.Note,
                IsCompleted = true,
                IsUpcoming = dto.IsUpcoming,
                MajorMistakes = dto.MajorMistakes,
                MinorMistakes = dto.MinorMistakes,
                Prompts = dto.Prompts,
                Result = dto.Result,
                ContinuityOverrideReason = dto.ContinuityOverrideReason,
                CreatedAt = DateTime.UtcNow
            };

            await _sessionRepository.AddAsync(sessionToSave);
        }

        // Recalculate track progress
        await _trackRepository.RecalculateTrackProgressAsync(track.Id);
        await _pointsDispatcher.OnSanadSessionSavedAsync(sessionToSave, instituteId, teacherId);

        var message = "تم حفظ جلسة العرض بنجاح";
        if (isNewSession && !sessionToSave.IsUpcoming)
        {
            var markedPresent = await _studentAttendanceService.EnsureStudentMarkedPresentAsync(
                dto.StudentId,
                dto.ClassId,
                dto.AssignedDate,
                instituteId
            );

            if (markedPresent)
            {
                message = "تم حفظ جلسة العرض بنجاح (تم تسجيل حضور الطالب تلقائياً)";
            }
        }

        return (true, message, warning, sessionToSave);
    }

    public async Task<List<SanadSessionDto>> GetSessionsByTrackIdAsync(Guid trackId)
    {
        var list = await _sessionRepository.GetSessionsByTrackIdAsync(trackId);
        return list.Select(MapToDto).ToList();
    }

    public async Task<List<SanadSessionDto>> GetSessionsByClassIdAsync(Guid classId, DateTime? from = null, DateTime? to = null)
    {
        var list = await _sessionRepository.GetSessionsByClassIdAndDateRangeAsync(classId, from, to);
        return list.Select(MapToDto).ToList();
    }

    public async Task<SanadSessionDto?> GetSessionByIdAsync(Guid sessionId)
    {
        var session = await _sessionRepository.GetByIdAsync(sessionId);
        return session != null ? MapToDto(session) : null;
    }

    public async Task<(bool Success, string Message)> UpdateSessionStatusAsync(Guid sessionId, AssignmentStatus status, SanadSessionResult? result = null)
    {
        var session = await _sessionRepository.GetByIdAsync(sessionId);
        if (session == null)
            return (false, "الجلسة غير موجودة");

        session.Status = status;
        if (result.HasValue)
        {
            session.Result = result.Value;
        }

        await _sessionRepository.UpdateAsync(session);
        await _trackRepository.RecalculateTrackProgressAsync(session.TrackId);
        var track = await _trackRepository.GetByIdAsync(session.TrackId);
        if (track != null)
            await _pointsDispatcher.OnSanadSessionSavedAsync(session, track.InstituteId);
        return (true, "تم تحديث حالة الجلسة بنجاح");
    }

    public async Task<(bool Success, string Message)> UpdateSessionNoteAsync(Guid sessionId, string? note)
    {
        var session = await _sessionRepository.GetByIdAsync(sessionId);
        if (session == null)
            return (false, "الجلسة غير موجودة");

        session.Note = note;
        await _sessionRepository.UpdateAsync(session);
        return (true, "تم تحديث الملاحظة بنجاح");
    }

    public async Task<(bool Success, string Message)> DeleteSessionAsync(Guid sessionId, Guid teacherId, Guid instituteId)
    {
        var session = await _sessionRepository.GetByIdAsync(sessionId);
        if (session == null)
            return (false, "الجلسة غير موجودة");

        var trackId = session.TrackId;
        var deleted = await _sessionRepository.DeleteAsync(sessionId);
        if (!deleted)
            return (false, "فشل في حذف الجلسة");

        await _trackRepository.RecalculateTrackProgressAsync(trackId);
        await _pointsDispatcher.OnSanadSessionDeletedAsync(session, instituteId, teacherId);
        return (true, "تم حذف الجلسة وإعادة حساب التقدم بنجاح");
    }

    private static SanadSessionDto MapToDto(SanadSession session)
    {
        var sFirst = session.Student?.StudentInfo?.FirstName ?? string.Empty;
        var sSecond = session.Student?.StudentInfo?.SecondName ?? string.Empty;

        var tFirst = session.Teacher?.TeacherInfo?.FirstName ?? string.Empty;
        var tSecond = session.Teacher?.TeacherInfo?.SecondName ?? string.Empty;

        return new SanadSessionDto
        {
            Id = session.Id,
            TrackId = session.TrackId,
            StudentId = session.StudentId,
            StudentName = $"{sFirst} {sSecond}".Trim(),
            ClassId = session.ClassId,
            ClassName = session.Class?.Name ?? string.Empty,
            TeacherId = session.TeacherId,
            TeacherName = $"{tFirst} {tSecond}".Trim(),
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
}
