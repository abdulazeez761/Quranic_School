using System;
using System.Threading;
using System.Threading.Tasks;
using Hafiz.Application.Interfaces.Services;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;

namespace Hafiz.Web.BackgroundServices
{
    /// <summary>
    /// خدمة خلفية يومية تفحص المراكز التي فعّلت خيار أرشفة الطلاب غير النشطين
    /// وتزيلهم من جميع الحلقات وتنقلهم إلى الأرشيف في الوقت المحدد عبر "StudentInactivity:DailyTime" (الافتراضي 03:00 صباحًا).
    /// </summary>
    public class InactiveStudentArchiverService : BackgroundService
    {
        private readonly IServiceScopeFactory _scopeFactory;
        private readonly ILogger<InactiveStudentArchiverService> _logger;
        private readonly TimeSpan _runAt;

        public InactiveStudentArchiverService(
            IServiceScopeFactory scopeFactory,
            ILogger<InactiveStudentArchiverService> logger,
            IConfiguration config
        )
        {
            _scopeFactory = scopeFactory;
            _logger = logger;
            _runAt = TimeSpan.TryParse(config["StudentInactivity:DailyTime"], out var t)
                ? t
                : new TimeSpan(3, 0, 0); // 03:00 صباحًا افتراضيًا (بعد النسخ الاحتياطي بساعة)
        }

        protected override async Task ExecuteAsync(CancellationToken stoppingToken)
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var delay = GetDelayUntilNextRun();
                _logger.LogInformation(
                    "فحص الطلاب غير النشطين القادم بعد {Delay} (الساعة {Time})",
                    delay,
                    _runAt
                );

                try
                {
                    await Task.Delay(delay, stoppingToken);
                }
                catch (OperationCanceledException)
                {
                    break;
                }

                try
                {
                    using var scope = _scopeFactory.CreateScope();
                    var inactivityService =
                        scope.ServiceProvider.GetRequiredService<IStudentInactivityService>();
                    var totalArchived = await inactivityService.ProcessAllInstitutesAsync(
                        stoppingToken
                    );
                    _logger.LogInformation(
                        "اكتمل الفحص اليومي للطلاب غير النشطين: تم أرشفة {Count} طالب",
                        totalArchived
                    );
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    _logger.LogError(ex, "فشل الفحص اليومي للطلاب غير النشطين");
                }
            }
        }

        private TimeSpan GetDelayUntilNextRun()
        {
            var now = DateTime.Now;
            var nextRun = now.Date.Add(_runAt);
            if (nextRun <= now)
                nextRun = nextRun.AddDays(1);
            return nextRun - now;
        }
    }
}
