using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Logging;
using SpeedtestWatcher.Application.Repositories.Interfaces;

namespace SpeedtestWatcher.Application.BackgroundServices;

internal partial class RetentionCleanupService : PeriodicBackgroundService
{
    private const int DaysOfProbeRounds = 30;

    private readonly ILogger<RetentionCleanupService> _logger;

    public RetentionCleanupService(IServiceScopeFactory scopeFactory, ILogger<RetentionCleanupService> logger) : base(scopeFactory, logger)
    {
        _logger = logger;
    }

    protected override TimeSpan Interval => TimeSpan.FromHours(1);

    protected override async Task RunOnceAsync(IServiceProvider services, CancellationToken stoppingToken)
    {
        var monitoring = services.GetRequiredService<IMonitoringRepository>();
        var removedRounds = await monitoring.RemoveOldRoundsAsync(DaysOfProbeRounds, stoppingToken);

        var retentionDays = (await services.GetRequiredService<ISettingsRepository>().GetAsync(stoppingToken)).RetentionDays;
        var removedOutages = 0;
        var deleted = 0;
        if (retentionDays > 0)
        {
            removedOutages = await monitoring.RemoveOldOutagesAsync(retentionDays, stoppingToken);
            deleted = await services.GetRequiredService<ISpeedtestRepository>().RemoveOldTestsAsync(retentionDays, stoppingToken);
            if (deleted > 0)
            {
                LogPruned(deleted, retentionDays);
            }
        }

        if (removedRounds + removedOutages + deleted > 0 && services.GetService<IStorageRepository>() is { } storage)
        {
            await storage.ReclaimSpaceAsync(stoppingToken);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Pruned {Count} speedtests older than {Days} days")]
    private partial void LogPruned(int count, int days);
}
