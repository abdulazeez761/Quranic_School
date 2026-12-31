using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Sanad;
using Hafiz.Application.Interfaces.Services;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;
using Hafiz.Repositories.Interfaces;

namespace Hafiz.Application.Services;

public class SanadEvaluationService : ISanadEvaluationService
{
    private readonly ISanadEvaluationRepository _evaluationRepository;
    private readonly IStudentSanadTrackRepository _trackRepository;
    private readonly IPointsActivityDispatcher _pointsDispatcher;

    public SanadEvaluationService(
        ISanadEvaluationRepository evaluationRepository,
        IStudentSanadTrackRepository trackRepository,
        IPointsActivityDispatcher pointsDispatcher)
    {
        _evaluationRepository = evaluationRepository;
        _trackRepository = trackRepository;
        _pointsDispatcher = pointsDispatcher;
    }

    public async Task<List<SanadEvaluationDto>> GetEvaluationsByTrackIdAsync(Guid trackId)
    {
        var list = await _evaluationRepository.GetEvaluationsByTrackIdAsync(trackId);
        return list.Select(e => new SanadEvaluationDto
        {
            Id = e.Id,
            TrackId = e.TrackId,
            ExaminerTeacherId = e.ExaminerTeacherId,
            ExaminerTeacherName = $"{e.ExaminerTeacher?.TeacherInfo?.FirstName} {e.ExaminerTeacher?.TeacherInfo?.SecondName}".Trim(),
            Type = e.Type,
            Date = e.Date,
            Score = e.Score,
            Passed = e.Passed,
            CoveredRange = e.CoveredRange,
            Notes = e.Notes
        }).ToList();
    }

    public async Task<(bool Success, string Message, SanadEvaluation? Evaluation)> AddEvaluationAsync(
        SanadEvaluationDto dto,
        Guid examinerTeacherId,
        Guid instituteId)
    {
        var track = await _trackRepository.GetByIdAsync(dto.TrackId);
        if (track == null || track.InstituteId != instituteId)
            return (false, "المسار غير موجود", null);

        var evaluation = new SanadEvaluation
        {
            TrackId = dto.TrackId,
            ExaminerTeacherId = examinerTeacherId,
            Type = dto.Type,
            Date = dto.Date == default ? DateTime.UtcNow : dto.Date,
            Score = dto.Score,
            Passed = dto.Passed,
            CoveredRange = dto.CoveredRange?.Trim(),
            Notes = dto.Notes?.Trim(),
            CreatedAt = DateTime.UtcNow
        };

        var saved = await _evaluationRepository.AddAsync(evaluation);
        await _pointsDispatcher.OnSanadEvaluationSavedAsync(saved, track.StudentId, instituteId, examinerTeacherId);
        return (true, "تم تسجيل نتيجة الاختبار بنجاح", saved);
    }

    public async Task<(bool Success, string Message)> DeleteEvaluationAsync(Guid evaluationId, Guid instituteId)
    {
        var eval = await _evaluationRepository.GetByIdAsync(evaluationId);
        if (eval == null)
            return (false, "سجل الاختبار غير موجود");

        var track = await _trackRepository.GetByIdAsync(eval.TrackId);
        var deleted = await _evaluationRepository.DeleteAsync(evaluationId);
        if (deleted && track != null)
            await _pointsDispatcher.OnSanadEvaluationDeletedAsync(eval, track.StudentId, instituteId);
        return (deleted, deleted ? "تم حذف الاختبار بنجاح" : "فشل في حذف الاختبار");
    }
}
