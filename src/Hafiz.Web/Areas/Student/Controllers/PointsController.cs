using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Points;
using Hafiz.Application.Interfaces.Services.Points;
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

    public PointsController(
        IPointsQueryService pointsQueryService,
        IPointsSettingsService settingsService,
        IRewardService rewardService,
        IRewardRedemptionService redemptionService
    )
    {
        _pointsQueryService = pointsQueryService;
        _settingsService = settingsService;
        _rewardService = rewardService;
        _redemptionService = redemptionService;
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
