using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using Hafiz.Application.Extensions;
using Hafiz.Application.Interfaces.Services;
using Hafiz.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hafiz.Areas.SuperAdmin.Controllers;

[Area("SuperAdmin")]
[Authorize(Roles = "SuperAdmin")]
public class ContactMessagesController : Controller
{
    private readonly IContactMessageService _contactMessageService;

    public ContactMessagesController(IContactMessageService contactMessageService)
    {
        _contactMessageService = contactMessageService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        ContactMessageStatus? status = null,
        string? search = null,
        int page = 1,
        int pageSize = 15
    )
    {
        var messages = await _contactMessageService.GetAllAsync(status, search);
        var paged = messages.ToPagedResult(page, pageSize);
        var counts = await _contactMessageService.GetStatusCountsAsync();

        ViewBag.ActiveStatus = status;
        ViewBag.Search = search;
        ViewBag.StatusCounts = counts;
        ViewBag.TotalCount = counts.Values.Sum();

        return View(paged);
    }

    [HttpGet]
    public async Task<IActionResult> Details(Guid id)
    {
        var message = await _contactMessageService.GetByIdAsync(id);
        if (message == null)
            return NotFound();

        if (message.Status == ContactMessageStatus.New)
        {
            await _contactMessageService.UpdateStatusAsync(id, ContactMessageStatus.Read);
            message.Status = ContactMessageStatus.Read;
            message.ReadAt ??= DateTime.UtcNow;
        }

        return View(message);
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateStatus(
        Guid id,
        ContactMessageStatus status,
        string? returnUrl = null
    )
    {
        var updated = await _contactMessageService.UpdateStatusAsync(id, status);
        if (!updated)
        {
            TempData["ErrorMessage"] = "تعذّر العثور على الرسالة المطلوبة.";
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = status switch
        {
            ContactMessageStatus.New => "تمت إعادة تمييز الرسالة كجديدة.",
            ContactMessageStatus.Read => "تم تمييز الرسالة كمقروءة.",
            ContactMessageStatus.Replied => "تم تمييز الرسالة كـ «تم الرد».",
            ContactMessageStatus.Archived => "تم نقل الرسالة إلى الأرشيف.",
            _ => "تم تحديث حالة الرسالة.",
        };

        if (!string.IsNullOrWhiteSpace(returnUrl) && Url.IsLocalUrl(returnUrl))
            return LocalRedirect(returnUrl);

        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> UpdateNotes(Guid id, string? adminNotes)
    {
        var updated = await _contactMessageService.UpdateAdminNotesAsync(id, adminNotes);
        if (!updated)
        {
            TempData["ErrorMessage"] = "تعذّر العثور على الرسالة المطلوبة.";
            return RedirectToAction(nameof(Index));
        }

        TempData["SuccessMessage"] = "تم حفظ الملاحظات الإدارية بنجاح.";
        return RedirectToAction(nameof(Details), new { id });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> Delete(Guid id)
    {
        var deleted = await _contactMessageService.DeleteAsync(id);
        TempData[deleted ? "SuccessMessage" : "ErrorMessage"] = deleted
            ? "تم حذف الرسالة بنجاح."
            : "تعذّر العثور على الرسالة المطلوبة.";

        return RedirectToAction(nameof(Index));
    }
}
