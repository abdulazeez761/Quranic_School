using System;
using System.Globalization;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Points;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Web.Helpers;
using Hafiz.Web.Models.Points;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hafiz.Areas.Student.Controllers;

[Area("Student")]
[Authorize(Roles = "Student")]
public class PointsController : Controller
{
    private readonly IPointsQueryService _pointsQueryService;
    private readonly IPointsSettingsService _settingsService;
    private readonly IRewardService _rewardService;
    private readonly IRewardRedemptionService _redemptionService;
    private readonly IPointsRealtimeStream _realtimeStream;

    public PointsController(
        IPointsQueryService pointsQueryService,
        IPointsSettingsService settingsService,
        IRewardService rewardService,
        IRewardRedemptionService redemptionService,
        IPointsRealtimeStream realtimeStream
    )
    {
        _pointsQueryService = pointsQueryService;
        _settingsService = settingsService;
        _rewardService = rewardService;
        _redemptionService = redemptionService;
        _realtimeStream = realtimeStream;
    }

    private Guid? GetStudentId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    private Guid? GetInstituteId() =>
        Guid.TryParse(User.FindFirstValue("InstituteId"), out var id) ? id : null;

    [HttpGet]
    public async Task<IActionResult> Index(
        string tab = "overview",
        int txPage = 1,
        int redeemPage = 1,
        CancellationToken ct = default
    )
    {
        var studentId = GetStudentId();
        var instituteId = GetInstituteId();
        if (!studentId.HasValue || !instituteId.HasValue)
            return Forbid();

        var settings = await _settingsService.GetAsync(instituteId.Value, ct);
        var balance = await _pointsQueryService.GetStudentBalanceAsync(
            instituteId.Value,
            studentId.Value,
            ct
        );

        var transactions = await _pointsQueryService.GetTransactionsAsync(
            instituteId.Value,
            new PointsTransactionFilterDto
            {
                StudentId = studentId.Value,
                Page = txPage,
                PageSize = 15,
            },
            ct
        );

        var rewards = await _rewardService.GetInstituteRewardsAsync(
            instituteId.Value,
            activeOnly: true,
            ct
        );

        var redemptions = await _redemptionService.GetStudentRedemptionsAsync(
            instituteId.Value,
            studentId.Value,
            redeemPage,
            15,
            ct
        );

        var vm = new StudentPointsPortalViewModel
        {
            IsPointsSystemEnabled = settings.IsEnabled,
            Balance = balance,
            Transactions = transactions,
            AvailableRewards = rewards,
            Redemptions = redemptions,
            ActiveTab = tab,
        };

        return View(vm);
    }

    /// <summary>
    /// SSE stream scoped strictly to the authenticated student's institute and relevant events.
    /// </summary>
    [HttpGet]
    public async Task Stream(CancellationToken ct)
    {
        var studentId = GetStudentId();
        var instituteId = GetInstituteId();
        if (!studentId.HasValue || !instituteId.HasValue)
        {
            Response.StatusCode = 403;
            return;
        }

        var stream = _realtimeStream.SubscribeInstituteAsync(instituteId.Value, ct);
        await SseStreamHelper.StreamAsync(
            HttpContext,
            stream,
            predicate: evt =>
                evt.StudentId == null
                || evt.StudentId == studentId.Value
                || evt.EventType
                    is PointsRealtimeEventType.SeasonChanged
                        or PointsRealtimeEventType.RewardChanged
                        or PointsRealtimeEventType.SettingsChanged,
            cancellationToken: ct
        );
    }

    [HttpGet]
    public async Task<IActionResult> Snapshot(CancellationToken ct)
    {
        var studentId = GetStudentId();
        var instituteId = GetInstituteId();
        if (!studentId.HasValue || !instituteId.HasValue)
            return Forbid();

        Response.Headers.CacheControl = "no-cache, no-store";
        var isArabic = CultureInfo.CurrentUICulture.Name.StartsWith("ar", StringComparison.OrdinalIgnoreCase);

        var balance = await _pointsQueryService.GetStudentBalanceAsync(
            instituteId.Value,
            studentId.Value,
            ct
        );
        var transactions = await _pointsQueryService.GetTransactionsAsync(
            instituteId.Value,
            new PointsTransactionFilterDto
            {
                StudentId = studentId.Value,
                Page = 1,
                PageSize = 15,
            },
            ct
        );
        var redemptions = await _redemptionService.GetStudentRedemptionsAsync(
            instituteId.Value,
            studentId.Value,
            1,
            15,
            ct
        );

        return Json(
            new
            {
                availablePoints = balance.AvailablePoints.ToString("0.##"),
                seasonPoints = balance.SeasonPoints.ToString("0.##"),
                lifetimePoints = balance.LifetimePoints.ToString("0.##"),
                activeSeasonName = balance.ActiveSeasonName ?? (isArabic ? "الموسم النشط" : "Active Season"),
                currentSeasonRank = balance.CurrentSeasonRank,
                transactionsTotal = transactions.TotalCount,
                redemptionsTotal = redemptions.TotalCount,
                transactions = transactions.Items.Select(tx => new
                {
                    description = tx.Description,
                    reason = tx.Reason,
                    categoryLabel = PointsViewHelper.CategoryLabel(tx.Category, isArabic),
                    points = tx.Points,
                    pointsFormatted = (tx.Points > 0 ? "+" : "") + tx.Points.ToString("0.##"),
                    isReversed = tx.IsReversed,
                    createdAt = tx.CreatedAtUtc.ToUserTime(HttpContext).ToString("yyyy-MM-dd HH:mm"),
                }),
            }
        );
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Redeem(RequestRedemptionDto dto, CancellationToken ct)
    {
        var studentId = GetStudentId();
        var instituteId = GetInstituteId();
        if (!studentId.HasValue || !instituteId.HasValue)
            return Forbid();

        var (success, message, _) = await _redemptionService.RequestRedemptionAsync(
            instituteId.Value,
            studentId.Value,
            dto,
            ct
        );

        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index), new { tab = "redemptions" });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CancelRedemption(Guid redemptionId, CancellationToken ct)
    {
        var studentId = GetStudentId();
        var instituteId = GetInstituteId();
        if (!studentId.HasValue || !instituteId.HasValue)
            return Forbid();

        var (success, message) = await _redemptionService.CancelByStudentAsync(
            instituteId.Value,
            studentId.Value,
            redemptionId,
            ct
        );

        TempData[success ? "Success" : "Error"] = message;
        return RedirectToAction(nameof(Index), new { tab = "redemptions" });
    }
}
