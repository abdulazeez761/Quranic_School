using System;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.Interfaces.Services.Points;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Hafiz.Web.BackgroundServices;

/// <summary>
/// Idempotent daily background job that automatically closes expired competition seasons
/// and initializes the next season per institute configuration.
/// </summary>
public class PointsSeasonTransitionService : BackgroundService
{
    private readonly IServiceScopeFactory _scopeFactory;
    private readonly ILogger<PointsSeasonTransitionService> _logger;
    private readonly TimeSpan _runAt;

    public PointsSeasonTransitionService(
        IServiceScopeFactory scopeFactory,
        ILogger<PointsSeasonTransitionService> logger,
        IConfiguration config
    )
    {
        _scopeFactory = scopeFactory;
        _logger = logger;
        _runAt = TimeSpan.TryParse(config["PointsSeason:DailyTime"], out var t)
            ? t
            : new TimeSpan(0, 10, 0); // 00:10 default
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            await Task.Delay(TimeSpan.FromSeconds(20), stoppingToken);
            await RunCycleAsync("الفحص التعويضي عند بدء التشغيل", stoppingToken);
        }
        catch (OperationCanceledException)
        {
            return;
        }

        while (!stoppingToken.IsCancellationRequested)
        {
            var delay = GetDelayUntilNextRun();
            try
            {
                await Task.Delay(delay, stoppingToken);
            }
            catch (OperationCanceledException)
            {
                break;
            }

            await RunCycleAsync("الفحص اليومي لمواسم النقاط", stoppingToken);
        }
    }

    private async Task RunCycleAsync(string label, CancellationToken stoppingToken)
    {
        try
        {
            using var scope = _scopeFactory.CreateScope();
            var seasonService = scope.ServiceProvider.GetRequiredService<IPointsSeasonService>();
            var transitioned = await seasonService.ProcessExpiredSeasonsAsync(null, stoppingToken);
            if (transitioned > 0)
            {
                _logger.LogInformation(
                    "اكتمل {Label}: تم إنهاء وتجديد {Count} موسم منتهي",
                    label,
                    transitioned
                );
            }
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            _logger.LogError(ex, "فشل {Label} لمواسم النقاط", label);
        }
    }

    private TimeSpan GetDelayUntilNextRun()
    {
        var now = DateTime.UtcNow;
        var nextRun = now.Date.Add(_runAt);
        if (nextRun <= now)
            nextRun = nextRun.AddDays(1);
        return nextRun - now;
    }
}
