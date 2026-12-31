using System;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.Common;
using Hafiz.Application.DTO.Points;
using Hafiz.Application.Interfaces.Repositories;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Repositories.Interfaces;

namespace Hafiz.Application.Services.Points;

public class RewardRedemptionService : IRewardRedemptionService
{
    private readonly IRewardRedemptionRepository _redemptionRepository;
    private readonly IPointsSettingsService _settingsService;
    private readonly IStudentRepository _studentRepository;
    private readonly IPointsRealtimeNotifier _realtimeNotifier;

    public RewardRedemptionService(
        IRewardRedemptionRepository redemptionRepository,
        IPointsSettingsService settingsService,
        IStudentRepository studentRepository,
        IPointsRealtimeNotifier realtimeNotifier
    )
    {
        _redemptionRepository = redemptionRepository;
        _settingsService = settingsService;
        _studentRepository = studentRepository;
        _realtimeNotifier = realtimeNotifier;
    }

    public Task<PagedResult<RewardRedemptionDto>> GetInstituteRedemptionsAsync(
        Guid instituteId,
        RedemptionFilterDto filter,
        CancellationToken ct = default
    )
    {
        return _redemptionRepository.GetPagedAsync(instituteId, filter, ct);
    }

    public Task<PagedResult<RewardRedemptionDto>> GetStudentRedemptionsAsync(
        Guid instituteId,
        Guid studentId,
        int page = 1,
        int pageSize = 20,
        CancellationToken ct = default
    )
    {
        return _redemptionRepository.GetPagedAsync(
            instituteId,
            new RedemptionFilterDto
            {
                StudentId = studentId,
                Page = page,
                PageSize = pageSize,
            },
            ct
        );
    }

    public async Task<(bool Success, string Message, Guid? RedemptionId)> RequestRedemptionAsync(
        Guid instituteId,
        Guid studentId,
        RequestRedemptionDto dto,
        CancellationToken ct = default
    )
    {
        var settings = await _settingsService.GetAsync(instituteId, ct);
        if (!settings.IsEnabled)
            return (false, "نظام النقاط والمكافآت غير مفعّل حالياً في هذا المركز.", null);

        // Tenant isolation: verify student strictly belongs to this institute
        var student = await _studentRepository.GetStudentBasicByIdAsync(studentId, instituteId);
        if (student == null)
            return (false, "الطالب غير مسجل في هذا المركز.", null);

        if (dto.Quantity < 1 || dto.Quantity > 50)
            return (false, "الكمية المطلوبة يجب أن تكون بين 1 و 50.", null);

        var result = await _redemptionRepository.ReserveAndCreateRedemptionAsync(
            instituteId,
            studentId,
            dto.RewardId,
            dto.Quantity,
            dto.StudentNotes,
            ct
        );

        if (result.Success)
        {
            await _realtimeNotifier.PublishInstituteUpdateAsync(
                instituteId,
                new PointsRealtimeEvent(PointsRealtimeEventType.RedemptionChanged, studentId),
                ct
            );
        }

        return result;
    }

    public async Task<(bool Success, string Message)> ApproveAsync(
        Guid instituteId,
        Guid redemptionId,
        Guid adminUserId,
        string? adminNotes = null,
        CancellationToken ct = default
    )
    {
        var existing = await _redemptionRepository.GetByIdAsync(redemptionId, instituteId, ct);
        var result = await _redemptionRepository.ApproveRedemptionAsync(
            instituteId,
            redemptionId,
            adminUserId,
            adminNotes?.Trim(),
            ct
        );

        if (result.Success)
        {
            await _realtimeNotifier.PublishInstituteUpdateAsync(
                instituteId,
                new PointsRealtimeEvent(PointsRealtimeEventType.RedemptionChanged, existing?.StudentId),
                ct
            );
        }

        return result;
    }

    public async Task<(bool Success, string Message)> MarkRedeemedAsync(
        Guid instituteId,
        Guid redemptionId,
        Guid adminUserId,
        string? adminNotes = null,
        CancellationToken ct = default
    )
    {
        var existing = await _redemptionRepository.GetByIdAsync(redemptionId, instituteId, ct);
        var result = await _redemptionRepository.MarkRedeemedAsync(
            instituteId,
            redemptionId,
            adminUserId,
            adminNotes?.Trim(),
            ct
        );

        if (result.Success)
        {
            await _realtimeNotifier.PublishInstituteUpdateAsync(
                instituteId,
                new PointsRealtimeEvent(PointsRealtimeEventType.RedemptionChanged, existing?.StudentId),
                ct
            );
        }

        return result;
    }

    public async Task<(bool Success, string Message)> RejectAsync(
        Guid instituteId,
        Guid redemptionId,
        Guid adminUserId,
        string reason,
        CancellationToken ct = default
    )
    {
        if (string.IsNullOrWhiteSpace(reason))
            return (false, "يرجى ذكر سبب رفض طلب الاستبدال.");

        var existing = await _redemptionRepository.GetByIdAsync(redemptionId, instituteId, ct);
        var result = await _redemptionRepository.RejectOrCancelWithRefundAsync(
            instituteId,
            redemptionId,
            adminUserId,
            isStudentCancel: false,
            reason: reason.Trim(),
            ct
        );

        if (result.Success)
        {
            await _realtimeNotifier.PublishInstituteUpdateAsync(
                instituteId,
                new PointsRealtimeEvent(PointsRealtimeEventType.RedemptionChanged, existing?.StudentId),
                ct
            );
        }

        return result;
    }

    public async Task<(bool Success, string Message)> CancelByStudentAsync(
        Guid instituteId,
        Guid studentId,
        Guid redemptionId,
        CancellationToken ct = default
    )
    {
        var result = await _redemptionRepository.RejectOrCancelWithRefundAsync(
            instituteId,
            redemptionId,
            studentId,
            isStudentCancel: true,
            reason: "إلغاء الطلب بواسطة الطالب",
            ct
        );

        if (result.Success)
        {
            await _realtimeNotifier.PublishInstituteUpdateAsync(
                instituteId,
                new PointsRealtimeEvent(PointsRealtimeEventType.RedemptionChanged, studentId),
                ct
            );
        }

        return result;
    }
}
