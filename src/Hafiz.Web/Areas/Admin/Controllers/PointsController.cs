using System;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Points;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Domain.Enums;
using Hafiz.Services.Interfaces;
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

    public PointsController(
        IPointsQueryService pointsQueryService,
        IPointsSettingsService settingsService,
        IPointsRuleService ruleService,
        IPointsSeasonService seasonService,
        ILeaderboardService leaderboardService,
        IManualPointsAdjustmentService adjustmentService,
        IStudentService studentService
    )
    {
        _pointsQueryService = pointsQueryService;
        _settingsService = settingsService;
        _ruleService = ruleService;
        _seasonService = seasonService;
        _leaderboardService = leaderboardService;
        _adjustmentService = adjustmentService;
        _studentService = studentService;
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
