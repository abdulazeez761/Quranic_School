using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Hafiz.Application.Common;
using Hafiz.Application.DTO.SuperAdmin;
using Hafiz.Application.Extensions;
using Hafiz.Application.Interfaces.Services;
using Hafiz.Domain.Entities;
using Hafiz.DTOs;
using Hafiz.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hafiz.Areas.SuperAdmin.Controllers
{
    [Area("SuperAdmin")]
    [Authorize(Roles = "SuperAdmin")]
    public class InstitutesController : Controller
    {
        private readonly IInstituteService _instituteService;
        private readonly IPlatformStatsService _platformStatsService;
        private readonly ISuperAdminUserService _userService;

        public InstitutesController(
            IInstituteService instituteService,
            IPlatformStatsService platformStatsService,
            ISuperAdminUserService userService
        )
        {
            _instituteService = instituteService;
            _platformStatsService = platformStatsService;
            _userService = userService;
        }

        [HttpGet]
        public async Task<IActionResult> Index(
            bool archived = false,
            int page = 1,
            int pageSize = 10,
            string? search = null
        )
        {
            List<Institute> institutes;
            if (archived)
            {
                institutes = await _instituteService.GetArchivedInstitutesAsync();
            }
            else
            {
                institutes = await _instituteService.GetAllAsync();
            }

            var list = institutes ?? new List<Institute>();
            var filtered = list.AsEnumerable();
            if (!string.IsNullOrWhiteSpace(search))
            {
                var term = search.Trim();
                filtered = filtered.Where(i =>
                    (i.Name != null && i.Name.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                    (i.PhoneNumber != null && i.PhoneNumber.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                    (i.Address != null && i.Address.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                    (i.Manager != null && (
                        (i.Manager.FirstName != null && i.Manager.FirstName.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                        (i.Manager.SecondName != null && i.Manager.SecondName.Contains(term, StringComparison.OrdinalIgnoreCase)) ||
                        (i.Manager.Email != null && i.Manager.Email.Contains(term, StringComparison.OrdinalIgnoreCase))
                    ))
                );
            }

            var pagedInstitutes = filtered.ToPagedResult(page, pageSize);

            var (activeCount, archivedCount) = await _instituteService.GetCountsAsync();
            var instituteSummaries = await _platformStatsService.GetAllInstituteSummariesAsync();
            ViewBag.IsArchived = archived;
            ViewBag.ActiveCount = activeCount;
            ViewBag.ArchivedCount = archivedCount;
            ViewBag.Search = search;
            ViewBag.InstituteStats = instituteSummaries;

            return View(pagedInstitutes);
        }

        [HttpGet]
        public IActionResult Create(
            string? adminName = null,
            string? adminEmail = null,
            string? adminPhone = null
        )
        {
            var dto = new CreateInstituteDto();
            if (!string.IsNullOrWhiteSpace(adminName))
            {
                var parts = adminName.Trim().Split(' ', 2, StringSplitOptions.RemoveEmptyEntries);
                dto.AdminFirstName = parts.Length > 0 ? parts[0] : string.Empty;
                dto.AdminSecondName = parts.Length > 1 ? parts[1] : string.Empty;
            }
            if (!string.IsNullOrWhiteSpace(adminEmail))
            {
                dto.AdminEmail = adminEmail.Trim();
            }
            if (!string.IsNullOrWhiteSpace(adminPhone))
            {
                dto.AdminPhoneNumber = adminPhone.Trim();
                dto.InstitutePhone = adminPhone.Trim();
            }

            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Create(CreateInstituteDto dto)
        {
            if (!ModelState.IsValid)
                return View(dto);

            var (success, errorMessage) = await _instituteService.CreateInstituteWithAdminAsync(
                dto
            );

            if (!success)
            {
                ModelState.AddModelError("", errorMessage);
                return View(dto);
            }

            TempData["SuccessMessage"] = "تم إنشاء المركز بنجاح!";
            return RedirectToAction(nameof(Index));
        }

        [HttpGet]
        public async Task<IActionResult> Details(Guid id)
        {
            var institute = await _instituteService.GetByIdAsync(id);
            if (institute == null)
                return NotFound();

            var detailedStats = await _platformStatsService.GetInstituteDetailedStatsAsync(id);
            var instituteUsers = await _userService.GetUsersAsync(
                new SuperAdminUserFilterDto
                {
                    InstituteId = id,
                    Archived = false,
                    Page = 1,
                    PageSize = 10,
                }
            );

            ViewBag.DetailedStats = detailedStats;
            ViewBag.StudentCount = detailedStats.ActiveStudentsCount;
            ViewBag.TeacherCount = detailedStats.TeachersCount;
            ViewBag.ClassCount = detailedStats.ClassesCount;
            ViewBag.Admins = await _instituteService.GetInstituteAdminsAsync(id);
            ViewBag.InstituteUsers = instituteUsers;

            return View(institute);
        }

        [HttpGet]
        public async Task<IActionResult> Edit(Guid id)
        {
            var institute = await _instituteService.GetByIdAsync(id);
            if (institute == null)
                return NotFound();

            var dto = new UpdateInstituteDto
            {
                Id = institute.Id,
                Name = institute.Name,
                Description = institute.Description,
                Address = institute.Address,
                PhoneNumber = institute.PhoneNumber,
                IsActive = institute.IsActive,
            };
            return View(dto);
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Edit(UpdateInstituteDto dto)
        {
            if (!ModelState.IsValid)
                return View(dto);

            var (success, errorMessage) = await _instituteService.UpdateAsync(dto);
            if (!success)
            {
                ModelState.AddModelError(string.Empty, errorMessage);
                return View(dto);
            }

            TempData["SuccessMessage"] = "تم تحديث بيانات المركز بنجاح.";
            return RedirectToAction(nameof(Details), new { id = dto.Id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> ToggleActive(Guid id, string? returnUrl = null)
        {
            var (success, _, message) = await _instituteService.ToggleActiveAsync(id);
            TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;

            if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
                return LocalRedirect(returnUrl);

            return RedirectToAction(nameof(Details), new { id });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> SetPrimaryManager(Guid instituteId, Guid adminId)
        {
            var (success, message) = await _userService.SetInstitutePrimaryManagerAsync(
                instituteId,
                adminId
            );
            TempData[success ? "SuccessMessage" : "ErrorMessage"] = message;
            return RedirectToAction(nameof(Details), new { id = instituteId });
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Delete(Guid id)
        {
            await _instituteService.DeleteAsync(id);
            TempData["SuccessMessage"] = "تمت أرشفة المركز بنجاح، ويمكنك استعادته من قسم الأرشيف.";
            return RedirectToAction(nameof(Index));
        }

        [HttpPost]
        [ValidateAntiForgeryToken]
        public async Task<IActionResult> Restore(Guid id)
        {
            var restored = await _instituteService.RestoreInstituteAsync(id);
            if (!restored)
            {
                TempData["ErrorMessage"] = "تعذر استعادة المركز أو أنه غير موجود.";
            }
            else
            {
                TempData["SuccessMessage"] = "تمت استعادة المركز بنجاح وإعادة تفعيله.";
            }
            return RedirectToAction(nameof(Index), new { archived = true });
        }
    }
}
