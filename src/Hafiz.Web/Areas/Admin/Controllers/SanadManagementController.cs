using System;
using System.Collections.Generic;
using System.Linq;
using System.Security.Claims;
using System.Threading.Tasks;
using Hafiz.Application.DTO.Sanad;
using Hafiz.Application.Interfaces.Services;
using Hafiz.Domain.Entities;
using Hafiz.Domain.Enums;
using Hafiz.Repositories.Interfaces;
using Hafiz.Services.Interfaces;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hafiz.Areas.Admin.Controllers;

[Area("Admin")]
[Authorize(Roles = "Admin")]
public class SanadManagementController : Controller
{
    private readonly IQuranRiwayaService _riwayaService;
    private readonly ISanadChainService _chainService;
    private readonly IStudentSanadService _studentSanadService;
    private readonly ISanadTrackService _trackService;
    private readonly ICertificateIssuanceService _certificateService;
    private readonly IStudentService _studentService;
    private readonly ITeacherService _teacherService;
    private readonly IUserRepository _userRepository;

    public SanadManagementController(
        IQuranRiwayaService riwayaService,
        ISanadChainService chainService,
        IStudentSanadService studentSanadService,
        ISanadTrackService trackService,
        ICertificateIssuanceService certificateService,
        IStudentService studentService,
        ITeacherService teacherService,
        IUserRepository userRepository)
    {
        _riwayaService = riwayaService;
        _chainService = chainService;
        _studentSanadService = studentSanadService;
        _trackService = trackService;
        _certificateService = certificateService;
        _studentService = studentService;
        _teacherService = teacherService;
        _userRepository = userRepository;
    }

    private Guid? GetInstituteId()
    {
        var claim = User.FindFirstValue("InstituteId");
        if (Guid.TryParse(claim, out var id))
            return id;

        var userIdStr = User.FindFirstValue(ClaimTypes.NameIdentifier);
        if (Guid.TryParse(userIdStr, out var userId))
        {
            var user = _userRepository.GetByIdAsync(userId).GetAwaiter().GetResult();
            return user?.InstituteId;
        }

        return null;
    }

    private Guid GetUserId()
    {
        var claim = User.FindFirstValue(ClaimTypes.NameIdentifier);
        return Guid.TryParse(claim, out var id) ? id : Guid.Empty;
    }

    [HttpGet]
    public async Task<IActionResult> Index(string tab = "overview")
    {
        var instituteId = GetInstituteId();
        if (!instituteId.HasValue)
            return Forbid();

        ViewBag.ActiveTab = tab;

        // 1. Riwayat catalog
        var riwayat = await _riwayaService.GetAllAvailableAsync(instituteId.Value, includeInactive: true);
        ViewBag.Riwayat = riwayat;

        // 2. Teacher chains
        var chains = await _chainService.GetInstituteChainsAsync(instituteId.Value);
        ViewBag.Chains = chains;

        // 3. Granted student sanads
        var sanads = await _studentSanadService.GetInstituteSanadsAsync(instituteId.Value);
        ViewBag.Sanads = sanads;

        // 4. Active & all tracks
        var tracks = await _trackService.GetInstituteTracksAsync(instituteId.Value);
        ViewBag.Tracks = tracks;

        // Dropdown helpers
        var teachers = await _teacherService.GetAllTeachersByInstituteAsync(instituteId.Value);
        ViewBag.Teachers = teachers.ToList();

        var students = await _studentService.GetAllByInstituteAsync(instituteId.Value);
        ViewBag.Students = students.ToList();

        // Stats summary
        ViewBag.TotalSanads = sanads.Count;
        ViewBag.ActiveTracksCount = tracks.Count(t => t.Status == SanadTrackStatus.Active);
        ViewBag.ReadyExamCount = tracks.Count(t => t.Status == SanadTrackStatus.ReadyForFinalExam);
        ViewBag.TotalChains = chains.Count;
        ViewBag.VerifiedChainsCount = chains.Count(c => c.IsVerified);

        return View();
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> VerifyChain(Guid chainId, bool isVerified)
    {
        var instituteId = GetInstituteId();
        var userId = GetUserId();
        if (!instituteId.HasValue)
            return BadRequest(new { success = false, message = "غير مصرح" });

        var (success, message) = await _chainService.VerifyChainAsync(chainId, isVerified, userId, instituteId.Value);
        return Json(new { success, message });
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> CreateChain([FromBody] SanadChainDto dto)
    {
        var instituteId = GetInstituteId();
        if (!instituteId.HasValue)
            return BadRequest(new { success = false, message = "غير مصرح" });

        var (success, message, chainId) = await _chainService.CreateChainAsync(dto, instituteId.Value);
        return Json(new { success, message, chainId });
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> DeleteChain(Guid chainId)
    {
        var instituteId = GetInstituteId();
        if (!instituteId.HasValue)
            return BadRequest(new { success = false, message = "غير مصرح" });

        var (success, message) = await _chainService.DeleteChainAsync(chainId, instituteId.Value);
        return Json(new { success, message });
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> AddExternalSanad([FromBody] AddExternalSanadDto dto)
    {
        var instituteId = GetInstituteId();
        var userId = GetUserId();
        if (!instituteId.HasValue)
            return BadRequest(new { success = false, message = "غير مصرح" });

        if (!ModelState.IsValid)
        {
            var errors = string.Join("; ", ModelState.Values.SelectMany(v => v.Errors).Select(e => e.ErrorMessage));
            return BadRequest(new { success = false, message = errors });
        }

        var (success, message, sanad) = await _studentSanadService.AddExternalSanadAsync(dto, userId, instituteId.Value);
        return Json(new { success, message, sanadId = sanad?.Id });
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> RevokeSanad(Guid sanadId, [FromForm] string reason)
    {
        var instituteId = GetInstituteId();
        var userId = GetUserId();
        if (!instituteId.HasValue)
            return BadRequest(new { success = false, message = "غير مصرح" });

        if (string.IsNullOrWhiteSpace(reason))
            return BadRequest(new { success = false, message = "سبب الإلغاء مطلوب" });

        var (success, message) = await _studentSanadService.RevokeSanadAsync(sanadId, reason, userId, instituteId.Value);
        return Json(new { success, message });
    }

    [HttpPost]
    [IgnoreAntiforgeryToken]
    public async Task<IActionResult> IssueCertificate(Guid sanadId)
    {
        var instituteId = GetInstituteId();
        var userId = GetUserId();
        if (!instituteId.HasValue)
            return BadRequest(new { success = false, message = "غير مصرح" });

        var baseUrl = $"{Request.Scheme}://{Request.Host}{Request.PathBase}";
        var cert = await _certificateService.IssueSanadCertificateAsync(
            sanadId,
            templateId: null,
            issuedBy: userId,
            baseUrl: baseUrl,
            instituteId: instituteId.Value);

        if (cert == null)
            return BadRequest(new { success = false, message = "تعذر إصدار الشهادة" });

        return Json(new
        {
            success = true,
            certificateId = cert.CertificateId,
            certificateNumber = cert.CertificateNumber,
            viewUrl = cert.CertificateId.HasValue ? $"/Certificates/View/{cert.CertificateId}" : null
        });
    }
}
