using System;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Domain.Entities;
using Hafiz.Models;

namespace Hafiz.Application.Interfaces.Services.Points;

/// <summary>
/// Application-level integration seam invoked by existing domain services
/// (Attendance, Wird, Matn, Sanad) without coupling them to points engine internals.
/// </summary>
public interface IPointsActivityDispatcher
{
    Task OnAttendanceRecordedAsync(
        StudentAttendance attendance,
        Guid? instituteId = null,
        Guid? performedByUserId = null,
        CancellationToken ct = default
    );

    Task OnWirdSavedAsync(
        WirdAssignment wird,
        Guid? instituteId = null,
        Guid? performedByUserId = null,
        CancellationToken ct = default
    );

    Task OnWirdDeletedAsync(
        WirdAssignment deletedWird,
        Guid? instituteId = null,
        Guid? performedByUserId = null,
        CancellationToken ct = default
    );

    Task OnMatnAssignmentSavedAsync(
        MatnAssignment assignment,
        Guid? instituteId = null,
        Guid? performedByUserId = null,
        CancellationToken ct = default
    );

    Task OnMatnAssignmentDeletedAsync(
        MatnAssignment deletedAssignment,
        Guid? instituteId = null,
        Guid? performedByUserId = null,
        CancellationToken ct = default
    );

    Task OnMatnProgressUpdatedAsync(
        StudentMatnProgress progress,
        Guid? instituteId = null,
        Guid? performedByUserId = null,
        CancellationToken ct = default
    );

    Task OnSanadSessionSavedAsync(
        SanadSession session,
        Guid instituteId,
        Guid? performedByUserId = null,
        CancellationToken ct = default
    );

    Task OnSanadSessionDeletedAsync(
        SanadSession deletedSession,
        Guid instituteId,
        Guid? performedByUserId = null,
        CancellationToken ct = default
    );

    Task OnSanadEvaluationSavedAsync(
        SanadEvaluation evaluation,
        Guid studentId,
        Guid instituteId,
        Guid? performedByUserId = null,
        CancellationToken ct = default
    );

    Task OnSanadEvaluationDeletedAsync(
        SanadEvaluation deletedEvaluation,
        Guid studentId,
        Guid instituteId,
        Guid? performedByUserId = null,
        CancellationToken ct = default
    );

    Task OnSanadGrantedAsync(
        StudentSanad sanad,
        Guid? performedByUserId = null,
        CancellationToken ct = default
    );

    Task OnSanadRevokedAsync(
        StudentSanad sanad,
        Guid? performedByUserId = null,
        CancellationToken ct = default
    );
}
