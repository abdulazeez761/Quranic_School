using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;
using Hafiz.Models;
using Hafiz.Repositories.Interfaces;
using Microsoft.Extensions.Logging;

namespace Hafiz.Application.Services.Points;

public class PointsActivityDispatcher : IPointsActivityDispatcher
{
    private readonly IPointsEngine _engine;
    private readonly IStudentRepository _studentRepository;
    private readonly IMatnRepository _matnRepository;
    private readonly IStudentMatnProgressRepository _matnProgressRepository;
    private readonly ILogger<PointsActivityDispatcher> _logger;

    public PointsActivityDispatcher(
        IPointsEngine engine,
        IStudentRepository studentRepository,
        IMatnRepository matnRepository,
        IStudentMatnProgressRepository matnProgressRepository,
        ILogger<PointsActivityDispatcher> logger
    )
    {
        _engine = engine;
        _studentRepository = studentRepository;
        _matnRepository = matnRepository;
        _matnProgressRepository = matnProgressRepository;
        _logger = logger;
    }

    public async Task OnAttendanceRecordedAsync(
        StudentAttendance attendance,
        Guid? instituteId = null,
        Guid? performedByUserId = null,
        CancellationToken ct = default
    )
    {
        if (attendance.Id == Guid.Empty)
            return;

        var resolvedInstituteId = await ResolveInstituteIdAsync(attendance.StudentId, instituteId);
        if (!resolvedInstituteId.HasValue)
            return;

        await ExecuteSafelyAsync(
            new PointsActivityEvent
            {
                InstituteId = resolvedInstituteId.Value,
                StudentId = attendance.StudentId,
                Category = PointsActivityCategory.Attendance,
                SourceType = PointsSourceType.StudentAttendance,
                SourceEntityId = attendance.Id,
                OccurredAtUtc = DateTime.UtcNow,
                PerformedByUserId = performedByUserId,
                AttendanceStatus = attendance.Status,
                ClassId = attendance.ClassId,
                ActivityDate = attendance.Date.Date,
            },
            ct
        );
    }

    public async Task OnWirdSavedAsync(
        WirdAssignment wird,
        Guid? instituteId = null,
        Guid? performedByUserId = null,
        CancellationToken ct = default
    )
    {
        if (wird.Id == Guid.Empty)
            return;

        var category = MapWirdCategory(wird.Type);
        if (!category.HasValue)
            return;

        var resolvedInstituteId = await ResolveInstituteIdAsync(wird.StudentId, instituteId);
        if (!resolvedInstituteId.HasValue)
            return;

        await ExecuteSafelyAsync(
            new PointsActivityEvent
            {
                InstituteId = resolvedInstituteId.Value,
                StudentId = wird.StudentId,
                Category = category.Value,
                SourceType = PointsSourceType.WirdAssignment,
                SourceEntityId = wird.Id,
                OccurredAtUtc = DateTime.UtcNow,
                PerformedByUserId = performedByUserId,
                ClassId = wird.ClassId,
                ActivityDate = wird.AssignedDate.Date,
                WirdType = wird.Type,
                WirdUnit = wird.AmountUnit,
                Quantity = wird.Amount,
                EquivalentPages = wird.EquivalentPages,
                Quality = wird.Status,
                IsCompleted = wird.IsCompleted || wird.Status != AssignmentStatus.notSet,
                IsUpcoming = wird.IsUpcoming,
            },
            ct
        );
    }

    public async Task OnWirdDeletedAsync(
        WirdAssignment deletedWird,
        Guid? instituteId = null,
        Guid? performedByUserId = null,
        CancellationToken ct = default
    )
    {
        if (deletedWird.Id == Guid.Empty)
            return;

        var category = MapWirdCategory(deletedWird.Type);
        if (!category.HasValue)
            return;

        var resolvedInstituteId = await ResolveInstituteIdAsync(deletedWird.StudentId, instituteId);
        if (!resolvedInstituteId.HasValue)
            return;

        await ExecuteSafelyAsync(
            new PointsActivityEvent
            {
                InstituteId = resolvedInstituteId.Value,
                StudentId = deletedWird.StudentId,
                Category = category.Value,
                SourceType = PointsSourceType.WirdAssignment,
                SourceEntityId = deletedWird.Id,
                OccurredAtUtc = DateTime.UtcNow,
                PerformedByUserId = performedByUserId,
                IsDeletion = true,
            },
            ct
        );
    }

    public async Task OnMatnAssignmentSavedAsync(
        MatnAssignment assignment,
        Guid? instituteId = null,
        Guid? performedByUserId = null,
        CancellationToken ct = default
    )
    {
        if (assignment.Id == Guid.Empty)
            return;

        var resolvedInstituteId = await ResolveInstituteIdAsync(assignment.StudentId, instituteId);
        if (!resolvedInstituteId.HasValue)
            return;

        await ExecuteSafelyAsync(
            new PointsActivityEvent
            {
                InstituteId = resolvedInstituteId.Value,
                StudentId = assignment.StudentId,
                Category = PointsActivityCategory.ScientificProgram,
                SourceType = PointsSourceType.MatnAssignment,
                SourceEntityId = assignment.Id,
                OccurredAtUtc = DateTime.UtcNow,
                PerformedByUserId = performedByUserId,
                ClassId = assignment.ClassId,
                ActivityDate = assignment.AssignedDate.Date,
                MatnPerformanceType = assignment.PerformanceType,
                MatnUnit = assignment.Unit,
                Quantity = assignment.Amount,
                Quality = assignment.Status,
                IsCompleted = assignment.IsCompleted || assignment.Status != AssignmentStatus.notSet,
                IsUpcoming = assignment.IsUpcoming,
                SubjectTitle = assignment.Matn?.Title ?? assignment.ChapterName,
            },
            ct
        );
    }

    public async Task OnMatnAssignmentDeletedAsync(
        MatnAssignment deletedAssignment,
        Guid? instituteId = null,
        Guid? performedByUserId = null,
        CancellationToken ct = default
    )
    {
        if (deletedAssignment.Id == Guid.Empty)
            return;

        var resolvedInstituteId = await ResolveInstituteIdAsync(
            deletedAssignment.StudentId,
            instituteId
        );
        if (!resolvedInstituteId.HasValue)
            return;

        await ExecuteSafelyAsync(
            new PointsActivityEvent
            {
                InstituteId = resolvedInstituteId.Value,
                StudentId = deletedAssignment.StudentId,
                Category = PointsActivityCategory.ScientificProgram,
                SourceType = PointsSourceType.MatnAssignment,
                SourceEntityId = deletedAssignment.Id,
                OccurredAtUtc = DateTime.UtcNow,
                PerformedByUserId = performedByUserId,
                IsDeletion = true,
            },
            ct
        );
    }

    public async Task OnMatnProgressUpdatedAsync(
        StudentMatnProgress progress,
        Guid? instituteId = null,
        Guid? performedByUserId = null,
        CancellationToken ct = default
    )
    {
        if (progress.Id == Guid.Empty)
            return;

        var resolvedInstituteId = await ResolveInstituteIdAsync(progress.StudentId, instituteId);
        if (!resolvedInstituteId.HasValue)
            return;

        var matn = progress.Matn ?? await _matnRepository.GetByIdAsync(progress.MatnId);
        bool programCompleted = false;

        if (matn?.StudyProgramId != null)
        {
            var programMatns = (await _matnRepository.GetByProgramIdAsync(matn.StudyProgramId.Value))
                .Where(m => m.IsActive)
                .ToList();

            if (programMatns.Count > 0)
            {
                var studentProgresses = (
                    await _matnProgressRepository.GetByStudentAsync(progress.StudentId)
                ).ToDictionary(p => p.MatnId, p => p);

                programCompleted = programMatns.All(m =>
                    studentProgresses.TryGetValue(m.Id, out var p)
                    && (
                        p.ExamStatus == ExamStatus.Passed
                        || (
                            p.StudyStatus == StudyStatus.Completed
                            && p.MemorizationStatus == MemorizationStatus.Memorized
                        )
                    )
                );
            }
        }

        await ExecuteSafelyAsync(
            new PointsActivityEvent
            {
                InstituteId = resolvedInstituteId.Value,
                StudentId = progress.StudentId,
                Category = PointsActivityCategory.ScientificProgram,
                SourceType = PointsSourceType.StudentMatnProgress,
                SourceEntityId = progress.Id,
                OccurredAtUtc = DateTime.UtcNow,
                PerformedByUserId = performedByUserId,
                StudyCompleted = progress.StudyStatus == StudyStatus.Completed,
                FullMatnMemorized = progress.MemorizationStatus == MemorizationStatus.Memorized,
                PassedExam = progress.ExamStatus == ExamStatus.Passed,
                Score = progress.Score,
                StudyProgramCompleted = programCompleted,
                SubjectTitle = matn?.Title,
            },
            ct
        );
    }

    public async Task OnSanadSessionSavedAsync(
        SanadSession session,
        Guid instituteId,
        Guid? performedByUserId = null,
        CancellationToken ct = default
    )
    {
        if (session.Id == Guid.Empty)
            return;

        await ExecuteSafelyAsync(
            new PointsActivityEvent
            {
                InstituteId = instituteId,
                StudentId = session.StudentId,
                Category = PointsActivityCategory.Sanad,
                SourceType = PointsSourceType.SanadSession,
                SourceEntityId = session.Id,
                OccurredAtUtc = DateTime.UtcNow,
                PerformedByUserId = performedByUserId,
                ClassId = session.ClassId,
                ActivityDate = session.AssignedDate.Date,
                WirdUnit = session.AmountUnit,
                Quantity = session.Amount,
                EquivalentPages = session.EquivalentPages,
                Quality = session.Status,
                IsCompleted = session.IsCompleted,
                IsUpcoming = session.IsUpcoming,
                SanadSessionResult = session.Result,
            },
            ct
        );
    }

    public async Task OnSanadSessionDeletedAsync(
        SanadSession deletedSession,
        Guid instituteId,
        Guid? performedByUserId = null,
        CancellationToken ct = default
    )
    {
        if (deletedSession.Id == Guid.Empty)
            return;

        await ExecuteSafelyAsync(
            new PointsActivityEvent
            {
                InstituteId = instituteId,
                StudentId = deletedSession.StudentId,
                Category = PointsActivityCategory.Sanad,
                SourceType = PointsSourceType.SanadSession,
                SourceEntityId = deletedSession.Id,
                OccurredAtUtc = DateTime.UtcNow,
                PerformedByUserId = performedByUserId,
                IsDeletion = true,
            },
            ct
        );
    }

    public async Task OnSanadEvaluationSavedAsync(
        SanadEvaluation evaluation,
        Guid studentId,
        Guid instituteId,
        Guid? performedByUserId = null,
        CancellationToken ct = default
    )
    {
        if (evaluation.Id == Guid.Empty)
            return;

        await ExecuteSafelyAsync(
            new PointsActivityEvent
            {
                InstituteId = instituteId,
                StudentId = studentId,
                Category = PointsActivityCategory.Sanad,
                SourceType = PointsSourceType.SanadEvaluation,
                SourceEntityId = evaluation.Id,
                OccurredAtUtc = DateTime.UtcNow,
                PerformedByUserId = performedByUserId,
                PassedExam = evaluation.Passed,
                Score = evaluation.Score,
            },
            ct
        );
    }

    public async Task OnSanadEvaluationDeletedAsync(
        SanadEvaluation deletedEvaluation,
        Guid studentId,
        Guid instituteId,
        Guid? performedByUserId = null,
        CancellationToken ct = default
    )
    {
        if (deletedEvaluation.Id == Guid.Empty)
            return;

        await ExecuteSafelyAsync(
            new PointsActivityEvent
            {
                InstituteId = instituteId,
                StudentId = studentId,
                Category = PointsActivityCategory.Sanad,
                SourceType = PointsSourceType.SanadEvaluation,
                SourceEntityId = deletedEvaluation.Id,
                OccurredAtUtc = DateTime.UtcNow,
                PerformedByUserId = performedByUserId,
                IsDeletion = true,
            },
            ct
        );
    }

    public async Task OnSanadGrantedAsync(
        StudentSanad sanad,
        Guid? performedByUserId = null,
        CancellationToken ct = default
    )
    {
        if (sanad.Id == Guid.Empty)
            return;

        await ExecuteSafelyAsync(
            new PointsActivityEvent
            {
                InstituteId = sanad.InstituteId,
                StudentId = sanad.StudentId,
                Category = PointsActivityCategory.Sanad,
                SourceType = PointsSourceType.StudentSanad,
                SourceEntityId = sanad.Id,
                OccurredAtUtc = DateTime.UtcNow,
                PerformedByUserId = performedByUserId,
                SanadGranted = sanad.Status == StudentSanadStatus.Active,
            },
            ct
        );
    }

    public async Task OnSanadRevokedAsync(
        StudentSanad sanad,
        Guid? performedByUserId = null,
        CancellationToken ct = default
    )
    {
        if (sanad.Id == Guid.Empty)
            return;

        await ExecuteSafelyAsync(
            new PointsActivityEvent
            {
                InstituteId = sanad.InstituteId,
                StudentId = sanad.StudentId,
                Category = PointsActivityCategory.Sanad,
                SourceType = PointsSourceType.StudentSanad,
                SourceEntityId = sanad.Id,
                OccurredAtUtc = DateTime.UtcNow,
                PerformedByUserId = performedByUserId,
                IsDeletion = true,
            },
            ct
        );
    }

    private async Task<Guid?> ResolveInstituteIdAsync(Guid studentId, Guid? instituteId)
    {
        if (instituteId.HasValue && instituteId.Value != Guid.Empty)
            return instituteId.Value;

        var student = await _studentRepository.GetStudentBasicByIdAsync(studentId);
        return student?.StudentInfo?.InstituteId;
    }

    private async Task ExecuteSafelyAsync(PointsActivityEvent activity, CancellationToken ct)
    {
        try
        {
            await _engine.ProcessActivityAsync(activity, ct);
        }
        catch (Exception ex)
        {
            // Never fail the primary academic workflow (attendance/wird/matn/sanad) if points processing encounters an unexpected error.
            _logger.LogError(
                ex,
                "Points engine failed to process {SourceType}:{SourceEntityId} for Student {StudentId}",
                activity.SourceType,
                activity.SourceEntityId,
                activity.StudentId
            );
        }
    }

    private static PointsActivityCategory? MapWirdCategory(AssignmentType type) =>
        type switch
        {
            AssignmentType.Memorization => PointsActivityCategory.Memorization,
            AssignmentType.Revision => PointsActivityCategory.Revision,
            AssignmentType.Tajwid => PointsActivityCategory.Tajwid,
            _ => null,
        };
}
