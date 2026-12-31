using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Points;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Domain.Enums;
using Hafiz.Web.Models.Points;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hafiz.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class PointsSettingsController : Controller
{
    private readonly IPointsSettingsService _settingsService;
    private readonly IPointsRuleService _ruleService;

    public PointsSettingsController(
        IPointsSettingsService settingsService,
        IPointsRuleService ruleService
    )
    {
        _settingsService = settingsService;
        _ruleService = ruleService;
    }

    private Guid? GetInstituteId() =>
        Guid.TryParse(User.FindFirstValue("InstituteId"), out var id) ? id : null;

    private Guid? GetUserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    [HttpGet]
    public async Task<IActionResult> Index(
        PointsActivityCategory? category = null,
        CancellationToken ct = default
    )
    {
        var instituteId = GetInstituteId();
        if (!instituteId.HasValue)
            return Forbid();

        var settings = await _settingsService.GetAsync(instituteId.Value, ct);
        var rules = await _ruleService.GetRulesAsync(instituteId.Value, category, false, ct);

        string? publicUrl = null;
        if (settings.PublicAccessEnabled && !string.IsNullOrWhiteSpace(settings.PublicAccessToken))
        {
            publicUrl =
                $"{Request.Scheme}://{Request.Host}{Request.PathBase}/Leaderboard/Public/{settings.PublicAccessToken}";
        }

        var vm = new AdminPointsSettingsViewModel
        {
            Engine = new UpdatePointsEngineOptionsDto
            {
                IsEnabled = settings.IsEnabled,
                AllowNegativeBalance = settings.AllowNegativeBalance,
                ExpirationPolicy = settings.ExpirationPolicy,
                ExpirationMonths = settings.ExpirationMonths,
                RoundingDecimals = settings.RoundingDecimals,
            },
            Season = new UpdatePointsSeasonOptionsDto
            {
                DefaultDurationMonths = settings.DefaultSeasonDurationMonths,
                AutoCreateNextSeason = settings.AutoCreateNextSeason,
                SeasonNamePrefix = settings.SeasonNamePrefix,
            },
            Leaderboard = new UpdateLeaderboardOptionsDto
            {
                IsEnabled = settings.LeaderboardEnabled,
                PublicAccessEnabled = settings.PublicAccessEnabled,
                PublicDisplayNameMode = settings.PublicDisplayNameMode,
                PublicTopCount = settings.PublicTopCount,
                ShowAchievementsOnPublic = settings.ShowAchievementsOnPublic,
            },
            PublicLeaderboardFullUrl = publicUrl,
            SelectedCategory = category,
            Rules = rules,
            UpdatedAtUtc = settings.UpdatedAtUtc,
        };

        return View(vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateEngineSettings(
        UpdatePointsEngineOptionsDto engine,
        CancellationToken ct
    )
    {
        var instituteId = GetInstituteId();
        var userId = GetUserId();
        if (!instituteId.HasValue || !userId.HasValue)
            return Forbid();

        try
        {
            await _settingsService.UpdateEngineOptionsAsync(
                instituteId.Value,
                engine,
                userId.Value,
                ct
            );
            TempData["SuccessMessage"] =
                "تم حفظ الإعدادات العامة لنظام النقاط بنجاح (تسري على العمليات المستقبلية).";
        }
        catch (Exception ex) when (ex is ArgumentException or ArgumentOutOfRangeException)
        {
            TempData["ErrorMessage"] = ex.Message;
        }

        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public IActionResult CreateRule(PointsActivityCategory? category = null)
    {
        var defaultCat = category ?? PointsActivityCategory.Attendance;
        var defaultType = defaultCat switch
        {
            PointsActivityCategory.Memorization => PointsActivityType.QuranMemorization,
            PointsActivityCategory.Revision => PointsActivityType.QuranRevision,
            PointsActivityCategory.Tajwid => PointsActivityType.QuranTajwid,
            PointsActivityCategory.ScientificProgram => PointsActivityType.MatnMemorized,
            PointsActivityCategory.Sanad => PointsActivityType.SanadSessionAccepted,
            PointsActivityCategory.Competition => PointsActivityType.CompetitionParticipation,
            PointsActivityCategory.CustomActivity => PointsActivityType.CustomActivity,
            _ => PointsActivityType.AttendancePresent,
        };

        return View(
            "RuleForm",
            new SavePointsRuleDto
            {
                Category = defaultCat,
                ActivityType = defaultType,
                PointsValue = 10m,
                IsActive = true,
            }
        );
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> CreateRule(SavePointsRuleDto dto, CancellationToken ct)
    {
        var instituteId = GetInstituteId();
        var userId = GetUserId();
        if (!instituteId.HasValue || !userId.HasValue)
            return Forbid();

        if (!ModelState.IsValid)
            return View("RuleForm", dto);

        var (success, message, _) = await _ruleService.CreateAsync(
            instituteId.Value,
            dto,
            userId.Value,
            ct
        );

        if (!success)
        {
            ModelState.AddModelError(string.Empty, message);
            return View("RuleForm", dto);
        }

        TempData["SuccessMessage"] = message;
        return RedirectToAction(nameof(Index), new { category = dto.Category });
    }

    [HttpGet]
    public async Task<IActionResult> EditRule(Guid id, CancellationToken ct)
    {
        var instituteId = GetInstituteId();
        if (!instituteId.HasValue)
            return Forbid();

        var rule = await _ruleService.GetByIdAsync(id, instituteId.Value, ct);
        if (rule == null)
            return NotFound();

        var dto = new SavePointsRuleDto
        {
            Id = rule.Id,
            Name = rule.Name,
            Description = rule.Description,
            Category = rule.Category,
            ActivityType = rule.ActivityType,
            CustomActivityCode = rule.CustomActivityCode,
            CalculationUnit = rule.CalculationUnit,
            PointsValue = rule.PointsValue,
            MinimumQuantity = rule.MinimumQuantity,
            ThresholdPeriodDays = rule.ThresholdPeriodDays,
            RequiredQuality = rule.RequiredQuality,
            MinimumScore = rule.MinimumScore,
            MaxPointsPerSession = rule.MaxPointsPerSession,
            MaxPointsPerDay = rule.MaxPointsPerDay,
            TriggerTiming = rule.TriggerTiming,
            IsActive = rule.IsActive,
            EffectiveFromUtc = rule.EffectiveFromUtc,
            EffectiveToUtc = rule.EffectiveToUtc,
            Priority = rule.Priority,
        };

        return View("RuleForm", dto);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EditRule(Guid id, SavePointsRuleDto dto, CancellationToken ct)
    {
        var instituteId = GetInstituteId();
        var userId = GetUserId();
        if (!instituteId.HasValue || !userId.HasValue)
            return Forbid();

        dto.Id = id;
        if (!ModelState.IsValid)
            return View("RuleForm", dto);

        var (success, message, _) = await _ruleService.UpdateAsync(
            instituteId.Value,
            id,
            dto,
            userId.Value,
            ct
        );

        if (!success)
        {
            ModelState.AddModelError(string.Empty, message);
            return View("RuleForm", dto);
        }

        TempData["SuccessMessage"] = message;
        return RedirectToAction(nameof(Index), new { category = dto.Category });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleRule(
        Guid id,
        PointsActivityCategory? category,
        CancellationToken ct
    )
    {
        var instituteId = GetInstituteId();
        var userId = GetUserId();
        if (!instituteId.HasValue || !userId.HasValue)
            return Forbid();

        var (success, message, _) = await _ruleService.ToggleActiveAsync(
            instituteId.Value,
            id,
            userId.Value,
            ct
        );

        TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Index), new { category });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> DeleteRule(
        Guid id,
        PointsActivityCategory? category,
        CancellationToken ct
    )
    {
        var instituteId = GetInstituteId();
        var userId = GetUserId();
        if (!instituteId.HasValue || !userId.HasValue)
            return Forbid();

        var (success, message) = await _ruleService.DeleteAsync(
            instituteId.Value,
            id,
            userId.Value,
            ct
        );

        TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Index), new { category });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RestoreDefaults(CancellationToken ct)
    {
        var instituteId = GetInstituteId();
        var userId = GetUserId();
        if (!instituteId.HasValue || !userId.HasValue)
            return Forbid();

        var added = await _ruleService.RestoreMissingDefaultRulesAsync(
            instituteId.Value,
            userId.Value,
            ct
        );
        TempData["SuccessMessage"] =
            added > 0
                ? $"تمت استعادة {added} قاعدة افتراضية ناقصة بنجاح."
                : "جميع القواعد الافتراضية موجودة مسبقاً.";

        return RedirectToAction(nameof(Index));
    }
}
