using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Points;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hafiz.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class RedemptionsController : Controller
{
    private readonly IRewardRedemptionService _redemptionService;

    public RedemptionsController(IRewardRedemptionService redemptionService)
    {
        _redemptionService = redemptionService;
    }

    private Guid? GetInstituteId() =>
        Guid.TryParse(User.FindFirstValue("InstituteId"), out var id) ? id : null;

    private Guid? GetUserId() =>
        Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id) ? id : null;

    [HttpGet]
    public async Task<IActionResult> Index(
        RewardRedemptionStatus? status = null,
        int page = 1,
        CancellationToken ct = default
    )
    {
        var instituteId = GetInstituteId();
        if (!instituteId.HasValue)
            return Forbid();

        var result = await _redemptionService.GetInstituteRedemptionsAsync(
            instituteId.Value,
            new RedemptionFilterDto
            {
                Status = status,
                Page = page,
                PageSize = 20,
            },
            ct
        );

        ViewBag.SelectedStatus = status;
        return View(result);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Approve(
        Guid id,
        string? adminNotes,
        RewardRedemptionStatus? statusFilter,
        CancellationToken ct
    )
    {
        var instituteId = GetInstituteId();
        var userId = GetUserId();
        if (!instituteId.HasValue || !userId.HasValue)
            return Forbid();

        var (success, message) = await _redemptionService.ApproveAsync(
            instituteId.Value,
            id,
            userId.Value,
            adminNotes,
            ct
        );

        TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Index), new { status = statusFilter });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> MarkRedeemed(
        Guid id,
        string? adminNotes,
        RewardRedemptionStatus? statusFilter,
        CancellationToken ct
    )
    {
        var instituteId = GetInstituteId();
        var userId = GetUserId();
        if (!instituteId.HasValue || !userId.HasValue)
            return Forbid();

        var (success, message) = await _redemptionService.MarkRedeemedAsync(
            instituteId.Value,
            id,
            userId.Value,
            adminNotes,
            ct
        );

        TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Index), new { status = statusFilter });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Reject(
        Guid id,
        string reason,
        RewardRedemptionStatus? statusFilter,
        CancellationToken ct
    )
    {
        var instituteId = GetInstituteId();
        var userId = GetUserId();
        if (!instituteId.HasValue || !userId.HasValue)
            return Forbid();

        var (success, message) = await _redemptionService.RejectAsync(
            instituteId.Value,
            id,
            userId.Value,
            reason,
            ct
        );

        TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Index), new { status = statusFilter });
    }
}
