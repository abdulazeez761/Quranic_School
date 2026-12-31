using System;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Points;
using Hafiz.Application.Interfaces.Repositories;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Domain.Enums;
using Hafiz.Repositories.Interfaces;

namespace Hafiz.Application.Services.Points;

public class ManualPointsAdjustmentService : IManualPointsAdjustmentService
{
    private readonly IStudentRepository _studentRepository;
    private readonly IPointsRuleRepository _ruleRepository;
    private readonly IPointsLedgerRepository _ledgerRepository;
    private readonly IPointsSettingsService _settingsService;
    private readonly IPointsSeasonService _seasonService;
    private readonly IPointsRealtimeNotifier _realtimeNotifier;

    public ManualPointsAdjustmentService(
        IStudentRepository studentRepository,
        IPointsRuleRepository ruleRepository,
        IPointsLedgerRepository ledgerRepository,
        IPointsSettingsService settingsService,
        IPointsSeasonService seasonService,
        IPointsRealtimeNotifier realtimeNotifier
    )
    {
        _studentRepository = studentRepository;
        _ruleRepository = ruleRepository;
        _ledgerRepository = ledgerRepository;
        _settingsService = settingsService;
        _seasonService = seasonService;
        _realtimeNotifier = realtimeNotifier;
    }

    public async Task<(bool Success, string Message, Guid? TransactionId)> ApplyManualAdjustmentAsync(
        Guid instituteId,
        ManualPointsAdjustmentDto dto,
        Guid adminUserId,
        CancellationToken ct = default
    )
    {
        if (dto.Amount == 0m)
            return (false, "قيمة التعديل لا يمكن أن تكون صفراً.", null);

        if (string.IsNullOrWhiteSpace(dto.Reason) || dto.Reason.Trim().Length < 3)
            return (false, "يجب كتابة سبب واضح للتعديل اليدوي.", null);

        // Tenant isolation: verify student belongs strictly to this institute
        var student = await _studentRepository.GetStudentBasicByIdAsync(dto.StudentId, instituteId);
        if (student == null)
            return (false, "الطالب غير موجود في هذا المركز.", null);

        var settings = await _settingsService.GetAsync(instituteId, ct);
        decimal amount = Math.Round(dto.Amount, settings.RoundingDecimals, MidpointRounding.AwayFromZero);

        Guid? seasonId = null;
        if (dto.IncludeInActiveSeason)
        {
            var activeSeason = await _seasonService.EnsureActiveSeasonAsync(instituteId, null, ct);
            seasonId = activeSeason.Id;
        }

        bool isCredit = amount > 0m;
        var entry = new ProposedLedgerEntry(
            Category: PointsActivityCategory.Manual,
            ActivityType: PointsActivityType.ManualAdjustment,
            TransactionKind: isCredit
                ? PointsTransactionKind.ManualCredit
                : PointsTransactionKind.ManualDebit,
            Points: amount,
            LifetimeDelta: isCredit ? amount : 0m,
            AvailableDelta: amount,
            SeasonDelta: dto.IncludeInActiveSeason ? amount : 0m,
            Description: isCredit
                ? $"تعديل إداري (إضافة {amount:0.##} نقطة)"
                : $"تعديل إداري (خصم {Math.Abs(amount):0.##} نقطة)",
            Reason: dto.Reason.Trim(),
            AppliedRuleId: null,
            AppliedRuleNameSnapshot: "تعديل يدوي من الإدارة",
            QuantitySnapshot: null,
            UnitSnapshot: null,
            IdempotencyKey: $"MANUAL:{Guid.NewGuid():N}",
            CountsAsAchievement: false
        );

        var result = await _ledgerRepository.CommitStandaloneTransactionAsync(
            new StandaloneLedgerCommand(
                InstituteId: instituteId,
                StudentId: dto.StudentId,
                SeasonId: seasonId,
                SourceType: PointsSourceType.ManualAdjustment,
                SourceEntityId: null,
                OccurredAtUtc: DateTime.UtcNow,
                PerformedByUserId: adminUserId,
                AllowNegativeBalance: settings.AllowNegativeBalance,
                Entry: entry
            ),
            ct
        );

        if (result.Success)
        {
            await _realtimeNotifier.PublishInstituteUpdateAsync(
                instituteId,
                new PointsRealtimeEvent(PointsRealtimeEventType.PointsChanged, dto.StudentId),
                ct
            );
        }

        return (result.Success, result.Message, result.PrimaryTransactionId);
    }

    public async Task<(bool Success, string Message, Guid? TransactionId)> AwardCustomOrProgramActivityAsync(
        Guid instituteId,
        RecordCustomActivityAwardDto dto,
        Guid adminUserId,
        CancellationToken ct = default
    )
    {
        var student = await _studentRepository.GetStudentBasicByIdAsync(dto.StudentId, instituteId);
        if (student == null)
            return (false, "الطالب غير موجود في هذا المركز.", null);

        var rule = await _ruleRepository.GetByIdAsync(dto.RuleId, instituteId, ct);
        if (rule == null || !rule.IsActive)
            return (false, "القاعدة المحددة غير موجودة أو غير مفعّلة.", null);

        var settings = await _settingsService.GetAsync(instituteId, ct);
        if (!settings.IsEnabled)
            return (false, "نظام النقاط غير مفعّل حالياً في إعدادات المركز.", null);

        if (rule.MinimumQuantity.HasValue && dto.Quantity < rule.MinimumQuantity.Value)
            return (false, $"الكمية المدخلة أقل من الحد الأدنى المطلوب للقاعدة ({rule.MinimumQuantity.Value:0.##}).", null);

        decimal rawPoints =
            rule.CalculationUnit == PointsCalculationUnit.Fixed
                ? rule.PointsValue
                : rule.PointsValue * dto.Quantity;

        if (rule.MaxPointsPerSession.HasValue && rawPoints > rule.MaxPointsPerSession.Value)
            rawPoints = rule.MaxPointsPerSession.Value;

        decimal finalPoints = Math.Round(rawPoints, settings.RoundingDecimals, MidpointRounding.AwayFromZero);
        if (finalPoints == 0m)
            return (false, "النقاط المحسوبة تساوي صفراً.", null);

        var activeSeason = await _seasonService.EnsureActiveSeasonAsync(instituteId, null, ct);
        bool isAward = finalPoints > 0m;

        var entry = new ProposedLedgerEntry(
            Category: rule.Category,
            ActivityType: rule.ActivityType,
            TransactionKind: isAward
                ? PointsTransactionKind.ActivityAward
                : PointsTransactionKind.ActivityDeduction,
            Points: finalPoints,
            LifetimeDelta: isAward ? finalPoints : 0m,
            AvailableDelta: finalPoints,
            SeasonDelta: finalPoints,
            Description: !string.IsNullOrWhiteSpace(dto.Description)
                ? dto.Description.Trim()
                : rule.Name,
            Reason: dto.Notes?.Trim(),
            AppliedRuleId: rule.Id,
            AppliedRuleNameSnapshot: rule.Name,
            QuantitySnapshot: rule.CalculationUnit == PointsCalculationUnit.Fixed ? null : dto.Quantity,
            UnitSnapshot: rule.CalculationUnit,
            IdempotencyKey: $"ACT:{Guid.NewGuid():N}",
            CountsAsAchievement: rule.ActivityType
                is PointsActivityType.CompetitionWin
                    or PointsActivityType.ScientificProgramCompleted
                    or PointsActivityType.ExamPassed
        );

        var result = await _ledgerRepository.CommitStandaloneTransactionAsync(
            new StandaloneLedgerCommand(
                InstituteId: instituteId,
                StudentId: dto.StudentId,
                SeasonId: activeSeason.Id,
                SourceType: PointsSourceType.CustomActivity,
                SourceEntityId: null,
                OccurredAtUtc: DateTime.UtcNow,
                PerformedByUserId: adminUserId,
                AllowNegativeBalance: settings.AllowNegativeBalance,
                Entry: entry
            ),
            ct
        );

        if (result.Success)
        {
            await _realtimeNotifier.PublishInstituteUpdateAsync(
                instituteId,
                new PointsRealtimeEvent(PointsRealtimeEventType.PointsChanged, dto.StudentId),
                ct
            );
        }

        return (result.Success, result.Message, result.PrimaryTransactionId);
    }
}
