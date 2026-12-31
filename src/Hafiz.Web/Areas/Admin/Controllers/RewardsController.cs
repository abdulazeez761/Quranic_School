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
public class RewardsController : Controller
{
    private readonly IRewardService _rewardService;
    private readonly IRewardImageStorage _imageStorage;

    public RewardsController(
        IRewardService rewardService,
        IRewardImageStorage imageStorage
    )
    {
        _rewardService = rewardService;
        _imageStorage = imageStorage;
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

        var rewards = await _rewardService.GetInstituteRewardsAsync(instituteId.Value, false, ct);
        return View(rewards);
    }

    [HttpGet]
    public IActionResult Create()
    {
        return View("RewardForm", new SaveRewardFormViewModel());
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Create(SaveRewardFormViewModel vm, CancellationToken ct)
    {
        var instituteId = GetInstituteId();
        var userId = GetUserId();
        if (!instituteId.HasValue || !userId.HasValue)
            return Forbid();

        if (!ModelState.IsValid)
            return View("RewardForm", vm);

        if (vm.ImageFile is { Length: > 0 })
        {
            await using var stream = vm.ImageFile.OpenReadStream();
            var (imgOk, url, imgErr) = await _imageStorage.SaveImageAsync(
                instituteId.Value,
                stream,
                vm.ImageFile.FileName,
                vm.ImageFile.Length,
                ct
            );
            if (!imgOk)
            {
                ModelState.AddModelError(string.Empty, imgErr ?? "تعذر رفع صورة المكافأة.");
                return View("RewardForm", vm);
            }
            vm.Reward.ImageUrl = url;
        }

        var (success, message, _) = await _rewardService.CreateAsync(
            instituteId.Value,
            vm.Reward,
            userId.Value,
            ct
        );

        if (!success)
        {
            ModelState.AddModelError(string.Empty, message);
            return View("RewardForm", vm);
        }

        TempData["SuccessMessage"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpGet]
    public async Task<IActionResult> Edit(Guid id, CancellationToken ct)
    {
        var instituteId = GetInstituteId();
        if (!instituteId.HasValue)
            return Forbid();

        var reward = await _rewardService.GetByIdAsync(id, instituteId.Value, ct);
        if (reward == null)
            return NotFound();

        var vm = new SaveRewardFormViewModel
        {
            Reward = new SaveRewardDto
            {
                Id = reward.Id,
                Name = reward.Name,
                Description = reward.Description,
                ImageUrl = reward.ImageUrl,
                PointsCost = reward.PointsCost,
                AvailableQuantity = reward.AvailableQuantity,
                IsUnlimitedStock = reward.IsUnlimitedStock,
                IsActive = reward.IsActive,
                DisplayOrder = reward.DisplayOrder,
            },
        };

        return View("RewardForm", vm);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Edit(Guid id, SaveRewardFormViewModel vm, CancellationToken ct)
    {
        var instituteId = GetInstituteId();
        var userId = GetUserId();
        if (!instituteId.HasValue || !userId.HasValue)
            return Forbid();

        vm.Reward.Id = id;
        if (!ModelState.IsValid)
            return View("RewardForm", vm);

        var existing = await _rewardService.GetByIdAsync(id, instituteId.Value, ct);
        if (existing == null)
            return NotFound();

        string? oldImageUrl = existing.ImageUrl;
        if (vm.ImageFile is { Length: > 0 })
        {
            await using var stream = vm.ImageFile.OpenReadStream();
            var (imgOk, url, imgErr) = await _imageStorage.SaveImageAsync(
                instituteId.Value,
                stream,
                vm.ImageFile.FileName,
                vm.ImageFile.Length,
                ct
            );
            if (!imgOk)
            {
                ModelState.AddModelError(string.Empty, imgErr ?? "تعذر رفع صورة المكافأة.");
                return View("RewardForm", vm);
            }
            vm.Reward.ImageUrl = url;
        }

        var (success, message, _) = await _rewardService.UpdateAsync(
            instituteId.Value,
            id,
            vm.Reward,
            userId.Value,
            ct
        );

        if (!success)
        {
            ModelState.AddModelError(string.Empty, message);
            return View("RewardForm", vm);
        }

        if (
            vm.ImageFile is { Length: > 0 }
            && !string.IsNullOrWhiteSpace(oldImageUrl)
            && !string.Equals(oldImageUrl, vm.Reward.ImageUrl, StringComparison.Ordinal)
        )
        {
            _imageStorage.DeleteImageIfLocal(oldImageUrl);
        }

        TempData["SuccessMessage"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> ToggleActive(Guid id, CancellationToken ct)
    {
        var instituteId = GetInstituteId();
        var userId = GetUserId();
        if (!instituteId.HasValue || !userId.HasValue)
            return Forbid();

        var (success, message, _) = await _rewardService.ToggleActiveAsync(
            instituteId.Value,
            id,
            userId.Value,
            ct
        );
        TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Index));
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id, CancellationToken ct)
    {
        var instituteId = GetInstituteId();
        var userId = GetUserId();
        if (!instituteId.HasValue || !userId.HasValue)
            return Forbid();

        var (success, message) = await _rewardService.DeleteAsync(
            instituteId.Value,
            id,
            userId.Value,
            ct
        );
        TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
        return RedirectToAction(nameof(Index));
    }
}
