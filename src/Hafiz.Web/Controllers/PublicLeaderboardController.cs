using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.Interfaces.Services.Points;
using Hafiz.Web.Helpers;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace Hafiz.Web.Controllers;

/// <summary>
/// Strictly read-only public leaderboard gated by an institute-controlled cryptographic token.
/// Exposes zero sensitive student data and zero administrative or mutation capabilities.
/// </summary>
[AllowAnonymous]
public class PublicLeaderboardController : Controller
{
    private readonly ILeaderboardService _leaderboardService;
    private readonly IPointsRealtimeStream _realtimeStream;

    public PublicLeaderboardController(
        ILeaderboardService leaderboardService,
        IPointsRealtimeStream realtimeStream
    )
    {
        _leaderboardService = leaderboardService;
        _realtimeStream = realtimeStream;
    }

    [HttpGet("Leaderboard/Public/{token}")]
    public async Task<IActionResult> Show(string token, CancellationToken ct)
    {
        var dto = await _leaderboardService.GetPublicLeaderboardByTokenAsync(token, ct);
        if (dto == null)
            return NotFound();

        ViewBag.PublicToken = token;
        return View(dto);
    }

    /// <summary>
    /// Public read-only SSE stream strictly gated by token. Immediately revokes &amp; closes
    /// if the administrator disables public access or rotates the token.
    /// </summary>
    [HttpGet("Leaderboard/Public/{token}/Stream")]
    public async Task Stream(string token, CancellationToken ct)
    {
        var instituteId = await _leaderboardService.ResolvePublicInstituteIdByTokenAsync(token, ct);
        if (!instituteId.HasValue)
        {
            Response.StatusCode = 404;
            return;
        }

        var stream = _realtimeStream.SubscribeInstituteAsync(instituteId.Value, ct);
        await SseStreamHelper.StreamAsync(
            HttpContext,
            stream,
            predicate: evt =>
                evt.EventType
                    is PointsRealtimeEventType.PointsChanged
                        or PointsRealtimeEventType.SeasonChanged
                        or PointsRealtimeEventType.SettingsChanged,
            verifyStillAllowed: async (evt, tokenCt) =>
            {
                if (evt.EventType != PointsRealtimeEventType.SettingsChanged)
                    return true;
                var stillValid = await _leaderboardService.ResolvePublicInstituteIdByTokenAsync(
                    token,
                    tokenCt
                );
                return stillValid.HasValue && stillValid.Value == instituteId.Value;
            },
            cancellationToken: ct
        );
    }

    [HttpGet("Leaderboard/Public/{token}/Snapshot")]
    public async Task<IActionResult> Snapshot(string token, CancellationToken ct)
    {
        var dto = await _leaderboardService.GetPublicLeaderboardByTokenAsync(token, ct);
        if (dto == null)
            return NotFound();

        Response.Headers.CacheControl = "no-cache, no-store";

        return Json(
            new
            {
                instituteName = dto.InstituteName,
                seasonName = dto.SeasonName,
                showAchievements = dto.ShowAchievements,
                entries = dto.Entries.Select(e => new
                {
                    rank = e.Rank,
                    displayName = e.DisplayName,
                    seasonPoints = e.SeasonPoints.ToString("0.##"),
                    achievementsCount = e.AchievementsCount,
                }),
            }
        );
    }
}
