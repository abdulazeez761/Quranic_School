using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Points;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Web.Models.Points;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hafiz.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class PointsSeasonsController : Controller
{
    private readonly IPointsSeasonService _seasonService;
    private readonly IPointsSettingsService _settingsService;

    public PointsSeasonsController(
        IPointsSeasonService seasonService,
        IPointsSettingsService settingsService
    )
    {
        _seasonService = seasonService;
        _settingsService = settingsService;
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

        await _seasonService.EnsureActiveSeasonAsync(instituteId.Value, null, ct);
        var seasons = await _seasonService.GetInstituteSeasonsAsync(instituteId.Value, ct);
        var settings = await _settingsService.GetAsync(instituteId.Value, ct);

        string? publicUrl = null;
        if (settings.PublicAccessEnabled && !string.IsNullOrWhiteSpace(settings.PublicAccessToken))
        {
            publicUrl =
                $"{Request.Scheme}://{Request.Host}{Request.PathBase}/Leaderboard/Public/{settings.PublicAccessToken}";
        }

        var today = DateTime.UtcNow.Date;
        var vm = new AdminSeasonsViewModel
        {
            Seasons = seasons,
            NewSeason = new CreatePointsSeasonDto
            {
                StartDateUtc = today,
                EndDateUtc = today.AddMonths(settings.DefaultSeasonDurationMonths),
                ActivateImmediately = true,
            },
            SeasonOptions = new UpdatePointsSeasonOptionsDto
            {
                DefaultDurationMonths = settings.DefaultSeasonDurationMonths,
                AutoCreateNextSeason = settings.AutoCreateNextSeason,
                SeasonNamePrefix = settings.SeasonNamePrefix,
            },
            LeaderboardOptions = new UpdateLeaderboardOptionsDto
            {
                IsEnabled = settings.LeaderboardEnabled,
                PublicAccessEnabled = settings.PublicAccessEnabled,
                PublicDisplayNameMode = settings.PublicDisplayNameMode,
                PublicTopCount = settings.PublicTopCount,
                ShowAchievementsOnPublic = settings.ShowAchievementsOnPublic,
            },
            PublicLeaderboardFullUrl = publicUrl,
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateSeason(CreatePointsSeasonDto newSeason, CancellationToken ct)
    {
        var instituteId = GetInstituteId();
        var userId = GetUserId();
        if (!instituteId.HasValue || !userId.HasValue)
            return Forbid();

        var (success, message, _) = await _seasonService.CreateSeasonAsync(
            instituteId.Value,
            newSeason,
            userId.Value,
            ct
        );

        TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CloseAndStartNext(Guid seasonId, CancellationToken ct)
    {
        var instituteId = GetInstituteId();
        var userId = GetUserId();
        if (!instituteId.HasValue || !userId.HasValue)
            return Forbid();

        var (success, message, _) = await _seasonService.CloseAndStartNextSeasonAsync(
            instituteId.Value,
            seasonId,
            userId.Value,
            ct
        );

        TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateSeasonOptions(
        UpdatePointsSeasonOptionsDto seasonOptions,
        CancellationToken ct
    )
    {
        var instituteId = GetInstituteId();
        var userId = GetUserId();
        if (!instituteId.HasValue || !userId.HasValue)
            return Forbid();

        try
        {
            await _settingsService.UpdateSeasonOptionsAsync(
                instituteId.Value,
                seasonOptions,
                userId.Value,
                ct
            );
            TempData["SuccessMessage"] = "تم حفظ إعدادات المواسم الافتراضية بنجاح.";
        }
        catch (Exception ex) when (ex is ArgumentException or ArgumentOutOfRangeException)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateLeaderboardOptions(
        UpdateLeaderboardOptionsDto leaderboardOptions,
        CancellationToken ct
    )
    {
        var instituteId = GetInstituteId();
        var userId = GetUserId();
        if (!instituteId.HasValue || !userId.HasValue)
            return Forbid();

        await _settingsService.UpdateLeaderboardOptionsAsync(
            instituteId.Value,
            leaderboardOptions,
            userId.Value,
            ct
        );

        TempData["SuccessMessage"] = "تم تحديث إعدادات لوحة الصدارة والمشاركة العامة بنجاح.";
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegeneratePublicToken(CancellationToken ct)
    {
        var instituteId = GetInstituteId();
        var userId = GetUserId();
        if (!instituteId.HasValue || !userId.HasValue)
            return Forbid();

        await _settingsService.RegeneratePublicTokenAsync(instituteId.Value, userId.Value, ct);
        TempData["SuccessMessage"] =
            "تم توليد رابط عام جديد بنجاح وإلغاء صلاحية الرابط السابق.";
        return RedirectToAction(nameof(Index));
    }
}
