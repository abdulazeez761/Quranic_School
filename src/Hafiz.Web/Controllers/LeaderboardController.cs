using System;
using System.Globalization;
using System.Linq;
using System.Security.Claims;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Domain.Enums;
using Hafiz.Web.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hafiz.Web.Controllers;

[Authorize(Roles = "Admin,Teacher,Student,Parent")]
public class LeaderboardController : Controller
{
    private readonly ILeaderboardService _leaderboardService;
    private readonly IPointsRealtimeStream _realtimeStream;

    public LeaderboardController(
        ILeaderboardService leaderboardService,
        IPointsRealtimeStream realtimeStream
    )
    {
        _leaderboardService = leaderboardService;
        _realtimeStream = realtimeStream;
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

    [HttpGet]
    public async Task Stream(CancellationToken ct)
    {
        var instituteClaim = User.FindFirstValue("InstituteId");
        if (!Guid.TryParse(instituteClaim, out var instituteId))
        {
            Response.StatusCode = 403;
            return;
        }

        var stream = _realtimeStream.SubscribeInstituteAsync(instituteId, ct);
        await SseStreamHelper.StreamAsync(
            HttpContext,
            stream,
            predicate: evt =>
                evt.EventType
                    is PointsRealtimeEventType.PointsChanged
                        or PointsRealtimeEventType.SeasonChanged
                        or PointsRealtimeEventType.SettingsChanged,
            cancellationToken: ct
        );
    }

    [HttpGet]
    public async Task<IActionResult> Snapshot(
        Guid? seasonId = null,
        PointsActivityCategory? category = null,
        int page = 1,
        CancellationToken ct = default
    )
    {
        var instituteClaim = User.FindFirstValue("InstituteId");
        if (!Guid.TryParse(instituteClaim, out var instituteId))
            return Forbid();

        Response.Headers.CacheControl = "no-cache, no-store";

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

        var isArabic = CultureInfo.CurrentUICulture.Name.StartsWith("ar", StringComparison.OrdinalIgnoreCase);

        return Json(
            new
            {
                isEnabled = model.IsEnabled,
                totalCount = model.TotalCount,
                page = model.Page,
                seasonName = model.SelectedSeason?.Name,
                seasonStatus = model.SelectedSeason != null
                    ? PointsViewHelper.SeasonStatusLabel(model.SelectedSeason.Status, isArabic)
                    : null,
                currentStudent = model.CurrentStudentEntry == null
                    ? null
                    : new
                    {
                        rank = model.CurrentStudentEntry.Rank,
                        displayName = model.CurrentStudentEntry.DisplayName,
                        seasonPoints = model.CurrentStudentEntry.SeasonPoints.ToString("0.##"),
                        earnedCount = model.CurrentStudentEntry.EarnedTransactionsCount,
                    },
                entries = model.Entries.Select(e => new
                {
                    rank = e.Rank,
                    displayName = e.DisplayName,
                    className = e.ClassName ?? "-",
                    earnedCount = e.EarnedTransactionsCount,
                    achievementsCount = e.AchievementsCount,
                    seasonPoints = e.SeasonPoints.ToString("0.##"),
                    isCurrentStudent = e.IsCurrentStudent,
                }),
            }
        );
    }
}
