using System;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Domain.Enums;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hafiz.Web.Controllers;

[Authorize(Roles = "Admin,Teacher,Student,Parent")]
public class LeaderboardController : Controller
{
    private readonly ILeaderboardService _leaderboardService;

    public LeaderboardController(ILeaderboardService leaderboardService)
    {
        _leaderboardService = leaderboardService;
    }

    [HttpGet]
    public async Task<IActionResult> Index(
        Guid? seasonId = null,
        PointsActivityCategory? category = null,
        int page = 1,
        CancellationToken ct = default
    )
    {
        var instituteClaim = User.FindFirstValue("InstituteId");
        if (!Guid.TryParse(instituteClaim, out var instituteId))
            return Forbid();

        Guid? currentStudentId = null;
        if (
            User.IsInRole("Student")
            && Guid.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var studentGuid)
        )
        {
            currentStudentId = studentGuid;
        }

        var model = await _leaderboardService.GetInstituteLeaderboardAsync(
            instituteId,
            seasonId,
            category,
            page,
            pageSize: 20,
            currentStudentId: currentStudentId,
            ct: ct
        );

        ViewData["RoleLayout"] = User.IsInRole("Admin")
            ? "~/Views/Shared/_AdminLayout.cshtml"
            : User.IsInRole("Teacher")
                ? "~/Views/Shared/_TeacherLayout.cshtml"
                : User.IsInRole("Parent")
                    ? "~/Views/Shared/_ParentLayout.cshtml"
                    : "~/Views/Shared/_StudentLayout.cshtml";

        return View(model);
    }
}
