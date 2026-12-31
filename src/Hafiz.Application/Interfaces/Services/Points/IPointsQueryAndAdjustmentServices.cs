using System;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.Common;
using Hafiz.Application.DTO.Points;

namespace Hafiz.Application.Interfaces.Services.Points;

public interface IPointsQueryService
{
    Task<StudentPointsBalanceDto> GetStudentBalanceAsync(
        Guid instituteId,
        Guid studentId,
        CancellationToken ct = default
    );

    Task<PagedResult<StudentPointsTransactionDto>> GetTransactionsAsync(
        Guid instituteId,
        PointsTransactionFilterDto filter,
        CancellationToken ct = default
    );

    Task<PointsDashboardSummaryDto> GetDashboardSummaryAsync(
        Guid instituteId,
        CancellationToken ct = default
    );
}

public interface IManualPointsAdjustmentService
{
    Task<(bool Success, string Message, Guid? TransactionId)> ApplyManualAdjustmentAsync(
        Guid instituteId,
        ManualPointsAdjustmentDto dto,
        Guid adminUserId,
        CancellationToken ct = default
    );

    Task<(bool Success, string Message, Guid? TransactionId)> AwardCustomOrProgramActivityAsync(
        Guid instituteId,
        RecordCustomActivityAwardDto dto,
        Guid adminUserId,
        CancellationToken ct = default
    );
}
