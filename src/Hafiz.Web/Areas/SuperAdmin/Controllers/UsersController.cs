using System;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Hafiz.Application.DTO.SuperAdmin;
using Hafiz.Application.Interfaces.Services;
using Hafiz.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hafiz.Areas.SuperAdmin.Controllers
{
    [Area("SuperAdmin")]
    [Authorize(Roles = "SuperAdmin")]
    public class UsersController : Controller
    {
        private readonly ISuperAdminUserService _userService;
        private readonly IInstituteService _instituteService;

        public UsersController(
            ISuperAdminUserService userService,
            IInstituteService instituteService
        )
        {
            _userService = userService;
            _instituteService = instituteService;
        }

        [HttpGet]
        public async Task<IActionResult> Index([FromQuery] SuperAdminUserFilterDto filter)
        {
            filter ??= new SuperAdminUserFilterDto();
            if (filter.Page < 1)
                filter.Page = 1;
            if (filter.PageSize < 1)
                filter.PageSize = 15;

            var pagedUsers = await _userService.GetUsersAsync(filter);
            var roleCounts = await _userService.GetRoleCountsAsync(filter.InstituteId, filter.Archived);
            var (activeCount, archivedCount) = await _userService.GetStatusCountsAsync(
                filter.InstituteId,
                filter.Role
            );
            var institutes = await _instituteService.GetAllAsync();

            ViewBag.Filter = filter;
            ViewBag.RoleCounts = roleCounts;
            ViewBag.ActiveCount = activeCount;
            ViewBag.ArchivedCount = archivedCount;
            ViewBag.Institutes = institutes.OrderBy(i => i.Name).ToList();
            ViewBag.CurrentUserId = GetCurrentUserId();

            return View(pagedUsers);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(Guid id, string? returnUrl = null)
        {
            var dto = await _userService.GetForEditAsync(id);
            if (dto == null)
                return NotFound();

            var institutes = await _instituteService.GetAllAsync();
            ViewBag.Institutes = institutes.OrderBy(i => i.Name).ToList();
            ViewBag.ReturnUrl = SanitizeReturnUrl(returnUrl);
            ViewBag.IsSelf = id == GetCurrentUserId();

            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(SuperAdminEditUserDto dto, string? returnUrl = null)
        {
            var safeReturnUrl = SanitizeReturnUrl(returnUrl);

            if (!ModelState.IsValid)
            {
                var institutes = await _instituteService.GetAllAsync();
                ViewBag.Institutes = institutes.OrderBy(i => i.Name).ToList();
                ViewBag.ReturnUrl = safeReturnUrl;
                ViewBag.IsSelf = dto.Id == GetCurrentUserId();
                return View(dto);
            }

            var (success, message) = await _userService.UpdateUserAsync(dto);
            if (!success)
            {
                ModelState.AddModelError(string.Empty, message);
                var institutes = await _instituteService.GetAllAsync();
                ViewBag.Institutes = institutes.OrderBy(i => i.Name).ToList();
                ViewBag.ReturnUrl = safeReturnUrl;
                ViewBag.IsSelf = dto.Id == GetCurrentUserId();
                return View(dto);
            }

            TempData["SuccessMessage"] = message;
            if (!string.IsNullOrEmpty(safeReturnUrl))
                return LocalRedirect(safeReturnUrl);

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> ResetPassword(Guid id, string? returnUrl = null)
        {
            var dto = await _userService.GetForPasswordResetAsync(id);
            if (dto == null)
                return NotFound();

            ViewBag.ReturnUrl = SanitizeReturnUrl(returnUrl);
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ResetPassword(
            SuperAdminResetPasswordDto dto,
            string? returnUrl = null
        )
        {
            var safeReturnUrl = SanitizeReturnUrl(returnUrl);

            if (!ModelState.IsValid)
            {
                var refreshed = await _userService.GetForPasswordResetAsync(dto.UserId);
                if (refreshed != null)
                {
                    dto.Username = refreshed.Username;
                    dto.FullName = refreshed.FullName;
                    dto.Role = refreshed.Role;
                    dto.InstituteName = refreshed.InstituteName;
                    dto.InstituteId = refreshed.InstituteId;
                }
                ViewBag.ReturnUrl = safeReturnUrl;
                return View(dto);
            }

            var (success, message) = await _userService.ResetPasswordAsync(
                dto.UserId,
                dto.NewPassword
            );
            if (!success)
            {
                ModelState.AddModelError(string.Empty, message);
                ViewBag.ReturnUrl = safeReturnUrl;
                return View(dto);
            }

            TempData["SuccessMessage"] = message;
            if (!string.IsNullOrEmpty(safeReturnUrl))
                return LocalRedirect(safeReturnUrl);

            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> CreateAdmin(Guid? instituteId = null, string? returnUrl = null)
        {
            var institutes = await _instituteService.GetAllAsync();
            ViewBag.Institutes = institutes.OrderBy(i => i.Name).ToList();
            ViewBag.ReturnUrl = SanitizeReturnUrl(returnUrl);

            var dto = new SuperAdminCreateAdminDto { InstituteId = instituteId };
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> CreateAdmin(
            SuperAdminCreateAdminDto dto,
            string? returnUrl = null
        )
        {
            var safeReturnUrl = SanitizeReturnUrl(returnUrl);

            if (!ModelState.IsValid)
            {
                var institutes = await _instituteService.GetAllAsync();
                ViewBag.Institutes = institutes.OrderBy(i => i.Name).ToList();
                ViewBag.ReturnUrl = safeReturnUrl;
                return View(dto);
            }

            var (success, message) = await _userService.CreateAdminAccountAsync(dto);
            if (!success)
            {
                ModelState.AddModelError(string.Empty, message);
                var institutes = await _instituteService.GetAllAsync();
                ViewBag.Institutes = institutes.OrderBy(i => i.Name).ToList();
                ViewBag.ReturnUrl = safeReturnUrl;
                return View(dto);
            }

            TempData["SuccessMessage"] = message;
            if (!string.IsNullOrEmpty(safeReturnUrl))
                return LocalRedirect(safeReturnUrl);

            if (dto.InstituteId.HasValue)
            {
                return RedirectToAction(
                    "Details",
                    "Institutes",
                    new { area = "SuperAdmin", id = dto.InstituteId.Value }
                );
            }

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Archive(Guid id, string? returnUrl = null)
        {
            var (success, message) = await _userService.ArchiveUserAsync(id, GetCurrentUserId());
            TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;

            var safeReturnUrl = SanitizeReturnUrl(returnUrl);
            if (!string.IsNullOrEmpty(safeReturnUrl))
                return LocalRedirect(safeReturnUrl);

            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(Guid id, string? returnUrl = null)
        {
            var (success, message) = await _userService.RestoreUserAsync(id);
            TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;

            var safeReturnUrl = SanitizeReturnUrl(returnUrl);
            if (!string.IsNullOrEmpty(safeReturnUrl))
                return LocalRedirect(safeReturnUrl);

            return RedirectToAction(nameof(Index), new { archived = true });
        }

        private Guid GetCurrentUserId()
        {
            var raw = User.FindFirstValue(ClaimTypes.NameIdentifier);
            return Guid.TryParse(raw, out var id) ? id : Guid.Empty;
        }

        private string? SanitizeReturnUrl(string? returnUrl) =>
            !string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl) ? returnUrl : null;
    }
}
