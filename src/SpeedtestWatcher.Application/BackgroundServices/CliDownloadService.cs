using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SpeedtestWatcher.Application.Models;
using SpeedtestWatcher.Application.Services.Interfaces;
using SpeedtestWatcher.Application.Services.Providers.Interfaces;

namespace SpeedtestWatcher.Application.BackgroundServices;

internal partial class CliDownloadService : BackgroundService
{
    private static readonly TimeSpan[] _retryDelays = [TimeSpan.FromSeconds(15), TimeSpan.FromMinutes(1), TimeSpan.FromMinutes(5)];

    private readonly IServiceProvider _serviceProvider;
    private readonly ILogger<CliDownloadService> _logger;

    public CliDownloadService(IServiceProvider serviceProvider, ILogger<CliDownloadService> logger)
    {
        _serviceProvider = serviceProvider;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        for (var attempt = 0; attempt <= _retryDelays.Length && !stoppingToken.IsCancellationRequested; attempt++)
        {
            try
            {
                using var scope = _serviceProvider.CreateScope();
                var cliBinaries = scope.ServiceProvider.GetRequiredService<ICliBinaryService>();
                await cliBinaries.EnsureBinariesAsync(stoppingToken);

                var providers = scope.ServiceProvider.GetServices<ISpeedtestProviderService>();
                var anyMissing = providers.Any(p => p.DownloadUrl(PlatformTarget.Current) != null && !cliBinaries.IsBinaryAvailable(p.Provider));
                if (!anyMissing) return;
            }
            catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
            {
                return;
            }
            catch (Exception ex)
            {
                LogDownloadFailed(ex);
            }

            if (attempt < _retryDelays.Length)
            {
                try
                {
                    await Task.Delay(_retryDelays[attempt], stoppingToken);
                }
                catch (OperationCanceledException) when (stoppingToken.IsCancellationRequested)
                {
                    return;
                }
            }
        }
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Failed to download CLI binaries during startup")]
    private partial void LogDownloadFailed(Exception exception);
}
