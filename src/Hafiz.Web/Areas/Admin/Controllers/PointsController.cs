using System;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Points;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Domain.Enums;
using Hafiz.Services.Interfaces;
using Hafiz.Web.Helpers;
using Hafiz.Web.Models.Points;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Rendering;

namespace Hafiz.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class PointsController : Controller
{
    private readonly IPointsQueryService _pointsQueryService;
    private readonly IPointsSettingsService _settingsService;
    private readonly IPointsRuleService _ruleService;
    private readonly IPointsSeasonService _seasonService;
    private readonly ILeaderboardService _leaderboardService;
    private readonly IManualPointsAdjustmentService _adjustmentService;
    private readonly IStudentService _studentService;
    private readonly IPointsRealtimeStream _realtimeStream;

    public PointsController(
        IPointsQueryService pointsQueryService,
        IPointsSettingsService settingsService,
        IPointsRuleService ruleService,
        IPointsSeasonService seasonService,
        ILeaderboardService leaderboardService,
        IManualPointsAdjustmentService adjustmentService,
        IStudentService studentService,
        IPointsRealtimeStream realtimeStream
    )
    {
        _pointsQueryService = pointsQueryService;
        _settingsService = settingsService;
        _ruleService = ruleService;
        _seasonService = seasonService;
        _leaderboardService = leaderboardService;
        _adjustmentService = adjustmentService;
        _studentService = studentService;
        _realtimeStream = realtimeStream;
    }

    private Guid? GetInstituteId() =>
        Guid.TryParse(User.FindFirstValue("InstituteId"), out var id) ? id : null;

    private Guid? GetUserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    [HttpGet]
    public async Task<IActionResult> Index(CancellationToken ct)
    {
        var instituteId = GetInstituteId();
        if (!instituteId.HasValue)
            return Forbid();

        var summary = await _pointsQueryService.GetDashboardSummaryAsync(instituteId.Value, ct);
        var settings = await _settingsService.GetAsync(instituteId.Value, ct);
        var leaderboard = await _leaderboardService.GetInstituteLeaderboardAsync(
            instituteId.Value,
            summary.ActiveSeasonId,
            null,
            page: 1,
            pageSize: 5,
            ct: ct
        );

        string? publicUrl = null;
        if (settings.PublicAccessEnabled && !string.IsNullOrWhiteSpace(settings.PublicAccessToken))
        {
            publicUrl =
                $"{Request.Scheme}://{Request.Host}{Request.PathBase}/Leaderboard/Public/{settings.PublicAccessToken}";
        }

        var vm = new AdminPointsDashboardViewModel
        {
            Summary = summary,
            TopStudents = leaderboard.Entries,
            Settings = settings,
            PublicLeaderboardFullUrl = publicUrl,
        };

        return View(vm);
    }

    /// <summary>
    /// Server-Sent Events (SSE) stream pushing real-time update signals strictly for the Admin's institute.
    /// </summary>
    [HttpGet]
    public async Task Stream(CancellationToken ct)
    {
        var instituteId = GetInstituteId();
        if (!instituteId.HasValue)
        {
            Response.StatusCode = 403;
            return;
        }

        var stream = _realtimeStream.SubscribeInstituteAsync(instituteId.Value, ct);
        await SseStreamHelper.StreamAsync(HttpContext, stream, cancellationToken: ct);
    }

    /// <summary>
    /// Lightweight JSON snapshot consumed by the Admin Points Dashboard on SSE update events.
    /// </summary>
    [HttpGet]
    public async Task<IActionResult> Snapshot(CancellationToken ct)
    {
        var instituteId = GetInstituteId();
        if (!instituteId.HasValue)
            return Forbid();

        Response.Headers.CacheControl = "no-cache, no-store";

        var summary = await _pointsQueryService.GetDashboardSummaryAsync(instituteId.Value, ct);
        var leaderboard = await _leaderboardService.GetInstituteLeaderboardAsync(
            instituteId.Value,
            summary.ActiveSeasonId,
            null,
            page: 1,
            pageSize: 5,
            ct: ct
        );

        return Json(
            new
            {
                isEnabled = summary.IsPointsSystemEnabled,
                activeSeasonName = summary.ActiveSeasonName ?? "غير محدد",
                activeSeasonEnd = summary.ActiveSeasonEndUtc?.ToString("yyyy-MM-dd"),
                totalSeasonPoints = summary.TotalSeasonPointsAwarded.ToString("0.##"),
                participatingStudentsCount = summary.ParticipatingStudentsCount,
                totalAvailablePoints = summary.TotalAvailablePointsInCirculation.ToString("0.##"),
                pendingRedemptionsCount = summary.PendingRedemptionsCount,
                activeRewardsCount = summary.ActiveRewardsCount,
                activeRulesCount = summary.ActiveRulesCount,
                topStudents = leaderboard.Entries.Select(s => new
                {
                    rank = s.Rank,
                    displayName = s.DisplayName,
                    className = s.ClassName ?? "-",
                    seasonPoints = s.SeasonPoints.ToString("0.##"),
                }),
                recentTransactions = summary.RecentTransactions.Select(tx => new
                {
                    studentName = tx.StudentName,
                    description = tx.Description,
                    categoryLabel = PointsViewHelper.CategoryLabel(tx.Category),
                    points = tx.Points,
                    pointsFormatted = (tx.Points > 0 ? "+" : "") + tx.Points.ToString("0.##"),
                    isReversed = tx.IsReversed,
                    createdAt = tx.CreatedAtUtc.ToUserTime(HttpContext).ToString("MM-dd HH:mm"),
                }),
            }
        );
    }

    [HttpGet]
    public async Task<IActionResult> Adjustments(CancellationToken ct)
    {
        var instituteId = GetInstituteId();
        if (!instituteId.HasValue)
            return Forbid();

        var vm = await BuildAdjustmentsViewModelAsync(instituteId.Value, ct);
        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ApplyManualAdjustment(
        ManualPointsAdjustmentDto manualAdjustment,
        CancellationToken ct
    )
    {
        var instituteId = GetInstituteId();
        var adminUserId = GetUserId();
        if (!instituteId.HasValue || !adminUserId.HasValue)
            return Forbid();

        var (success, message, _) = await _adjustmentService.ApplyManualAdjustmentAsync(
            instituteId.Value,
            manualAdjustment,
            adminUserId.Value,
            ct
        );

        TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Adjustments));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AwardCustomActivity(
        RecordCustomActivityAwardDto customAward,
        CancellationToken ct
    )
    {
        var instituteId = GetInstituteId();
        var adminUserId = GetUserId();
        if (!instituteId.HasValue || !adminUserId.HasValue)
            return Forbid();

        var (success, message, _) = await _adjustmentService.AwardCustomOrProgramActivityAsync(
            instituteId.Value,
            customAward,
            adminUserId.Value,
            ct
        );

        TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Adjustments));
    }

    [HttpGet]
    public async Task<IActionResult> Transactions(
        Guid? studentId = null,
        Guid? seasonId = null,
        PointsActivityCategory? category = null,
        PointsTransactionKind? kind = null,
        int page = 1,
        CancellationToken ct = default
    )
    {
        var instituteId = GetInstituteId();
        if (!instituteId.HasValue)
            return Forbid();

        var filter = new PointsTransactionFilterDto
        {
            StudentId = studentId,
            SeasonId = seasonId,
            Category = category,
            Kind = kind,
            Page = page,
            PageSize = 25,
        };

        var result = await _pointsQueryService.GetTransactionsAsync(instituteId.Value, filter, ct);
        var students = await _studentService.GetAllByInstituteAsync(instituteId.Value);
        var seasons = await _seasonService.GetInstituteSeasonsAsync(instituteId.Value, ct);

        var vm = new AdminTransactionsViewModel
        {
            Filter = filter,
            Page = result,
            Students = students
                .OrderBy(s => s.StudentInfo?.FirstName)
                .Select(s => new SelectListItem
                {
                    Value = s.UserId.ToString(),
                    Text = s.StudentInfo?.FullName ?? s.UserId.ToString(),
                    Selected = studentId.HasValue && s.UserId == studentId.Value,
                })
                .ToList(),
            Seasons = seasons
                .Select(s => new SelectListItem
                {
                    Value = s.Id.ToString(),
                    Text = s.Name,
                    Selected = seasonId.HasValue && s.Id == seasonId.Value,
                })
                .ToList(),
        };

        return View(vm);
    }

    private async Task<AdminPointsAdjustmentViewModel> BuildAdjustmentsViewModelAsync(
        Guid instituteId,
        CancellationToken ct
    )
    {
        var students = await _studentService.GetAllByInstituteAsync(instituteId);
        var allRules = await _ruleService.GetRulesAsync(instituteId, activeOnly: true, ct: ct);
        var awardableRules = allRules
            .Where(r =>
                r.Category
                    is PointsActivityCategory.Competition
                        or PointsActivityCategory.CustomActivity
                        or PointsActivityCategory.ScientificProgram
            )
            .ToList();

        var recentManual = await _pointsQueryService.GetTransactionsAsync(
            instituteId,
            new PointsTransactionFilterDto
            {
                Category = PointsActivityCategory.Manual,
                Page = 1,
                PageSize = 15,
            },
            ct
        );

        return new AdminPointsAdjustmentViewModel
        {
            Students = students
                .OrderBy(s => s.StudentInfo?.FirstName)
                .Select(s => new SelectListItem
                {
                    Value = s.UserId.ToString(),
                    Text = s.StudentInfo?.FullName ?? s.UserId.ToString(),
                })
                .ToList(),
            CustomAndProgramRules = awardableRules
                .Select(r => new SelectListItem
                {
                    Value = r.Id.ToString(),
                    Text = $"{r.Name} ({r.PointsValue:0.##} نقطة)",
                })
                .ToList(),
            RecentManualTransactions = recentManual.Items.ToList(),
        };
    }
}
