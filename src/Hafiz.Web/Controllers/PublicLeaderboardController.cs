using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.Interfaces.Services.Points;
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

    public PublicLeaderboardController(ILeaderboardService leaderboardService)
    {
        _leaderboardService = leaderboardService;
    }

    [HttpGet("Leaderboard/Public/{token}")]
    public async Task<IActionResult> Show(string token, CancellationToken ct)
    {
        var dto = await _leaderboardService.GetPublicLeaderboardByTokenAsync(token, ct);
        if (dto == null)
            return NotFound();

        return View(dto);
    }
}
