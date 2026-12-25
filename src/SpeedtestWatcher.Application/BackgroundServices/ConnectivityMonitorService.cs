using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Logging;
using SpeedtestWatcher.Application.Configuration;
using SpeedtestWatcher.Application.Enums;
using SpeedtestWatcher.Application.Models;
using SpeedtestWatcher.Application.Models.Entities;
using SpeedtestWatcher.Application.Models.Events;
using SpeedtestWatcher.Application.Repositories.Interfaces;
using SpeedtestWatcher.Application.Services;
using SpeedtestWatcher.Application.Services.Interfaces;
using SpeedtestWatcher.Application.Utils;

namespace SpeedtestWatcher.Application.BackgroundServices;

internal sealed partial class ConnectivityMonitorService : BackgroundService
{
    private static readonly TimeSpan _idleWait = TimeSpan.FromSeconds(30);
    private static readonly TimeSpan _betweenReconnectTests = TimeSpan.FromHours(1);

    private readonly IServiceScopeFactory _scopes;
    private readonly IConnectionProbeService _probe;
    private readonly ConnectionStateService _state;
    private readonly RunStateService _runState;
    private readonly IAppEventService _events;
    private readonly TimeProvider _time;
    private readonly ILogger<ConnectivityMonitorService> _logger;
    private readonly OutageTracker _tracker = new();

    private CancellationTokenSource _settingsChanged = new();
    private MonitoringSettings? _cachedSettings;
    private volatile bool _settingsDirty = true;
    private bool _reconciledOpenOutage;
    private int? _sessionId;
    private DateTime? _lastReconnectTest;

    public ConnectivityMonitorService(
        IServiceScopeFactory scopes,
        IConnectionProbeService probe,
        ConnectionStateService state,
        RunStateService runState,
        IAppEventService events,
        TimeProvider time,
        ILogger<ConnectivityMonitorService> logger)
    {
        _scopes = scopes;
        _probe = probe;
        _state = state;
        _runState = runState;
        _events = events;
        _time = time;
        _logger = logger;
    }

    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        _events.SettingsChanged += OnSettingsChanged;
        try
        {
            while (!stoppingToken.IsCancellationRequested)
            {
                var settings = await ReadSettingsAsync(stoppingToken);
                try
                {
                    if (settings.Watching) await RoundAsync(settings, stoppingToken);
                    else StopWatching();
                }
                catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
                {
                    LogRoundFailed(ex);
                }

                await BackgroundDelay.WaitUntilAsync(
                    _time.GetUtcNow().UtcDateTime + (settings.Watching ? settings.Interval : _idleWait),
                    _time,
                    stoppingToken,
                    _settingsChanged.Token);
            }
        }
        finally
        {
            _events.SettingsChanged -= OnSettingsChanged;
            StopWatching();
        }
    }

    public override void Dispose()
    {
        _settingsChanged.Dispose();
        base.Dispose();
    }

    private async Task RoundAsync(MonitoringSettings settings, CancellationToken stoppingToken)
    {
        var duringTest = _runState.IsRunning;
        var result = await _probe.ProbeAsync(settings.Targets, MonitoringSettings.ProbeTimeout, stoppingToken);
        var at = _time.GetUtcNow().UtcDateTime;

        using var scope = _scopes.CreateScope();
        var monitoring = scope.ServiceProvider.GetRequiredService<IMonitoringRepository>();

        if (!_reconciledOpenOutage)
        {
            _reconciledOpenOutage = true;
            if (await monitoring.GetOpenOutageAsync(stoppingToken) != null)
            {
                _tracker.ResumeDown();
            }
        }

        _sessionId = await monitoring.RecordRoundAsync(new ProbeRound
        {
            At = at,
            Passed = result.Passed,
            Answered = result.Answered,
            Asked = result.Asked,
            FastestMilliseconds = result.FastestMilliseconds,
            DuringTest = duringTest
        }, _sessionId, stoppingToken);

        if (duringTest && !result.Passed) return;

        var change = _tracker.Record(result.Passed, settings);
        _state.Update(_tracker.Health, at, result.FastestMilliseconds);
        if (change == ConnectionChange.None) return;

        await ChangedAsync(change, at, settings, scope.ServiceProvider, monitoring, stoppingToken);
    }

    private async Task ChangedAsync(
        ConnectionChange change,
        DateTime at,
        MonitoringSettings settings,
        IServiceProvider services,
        IMonitoringRepository monitoring,
        CancellationToken stoppingToken)
    {
        var integrations = services.GetRequiredService<IIntegrationDispatchService>();

        if (change == ConnectionChange.WentDown)
        {
            var since = at - TimeSpan.FromSeconds(settings.IntervalSeconds * (settings.RoundsToGoDown - 1));
            await monitoring.StartOutageAsync(since, stoppingToken);
            LogConnectionLost(since);
            await integrations.PublishAsync(new ConnectionLost(since), stoppingToken);
            return;
        }

        var outage = await monitoring.EndOpenOutageAsync(at, stoppingToken);
        var downtime = outage?.Length ?? TimeSpan.Zero;
        LogConnectionRestored(downtime.TotalSeconds);
        await integrations.PublishAsync(new ConnectionRestored(at, downtime), stoppingToken);

        if (settings.TestAfterReconnect) TriggerTestAfterReconnect(at, stoppingToken);
    }

    private void TriggerTestAfterReconnect(DateTime at, CancellationToken stoppingToken)
    {
        if (_lastReconnectTest is { } last && at - last < _betweenReconnectTests) return;

        _lastReconnectTest = at;
        LogTestingAfterReconnect();
        _ = Task.Run(() => RunReconnectTestInOwnScopeAsync(stoppingToken), CancellationToken.None);
    }

    private async Task RunReconnectTestInOwnScopeAsync(CancellationToken stoppingToken)
    {
        try
        {
            using var scope = _scopes.CreateScope();
            await scope.ServiceProvider.GetRequiredService<SpeedtestRunService>().RunAsync(TestType.Auto, cancellationToken: stoppingToken);
        }
        catch (Exception ex) when (!stoppingToken.IsCancellationRequested)
        {
            LogReconnectTestFailed(ex);
        }
    }

    private void StopWatching()
    {
        if (_sessionId == null && _tracker.Health == ConnectionHealth.Unknown) return;

        _sessionId = null;
        _reconciledOpenOutage = false;
        _tracker.Forget();
        _state.StopWatching();
    }

    private void OnSettingsChanged(IReadOnlyDictionary<string, string> changes)
    {
        if (changes.Keys.Any(key => key.StartsWith("monitoring", StringComparison.OrdinalIgnoreCase)))
        {
            _settingsDirty = true;
            var previous = Interlocked.Exchange(ref _settingsChanged, new CancellationTokenSource());
            previous.Cancel();
            previous.Dispose();
        }
    }

    private async Task<MonitoringSettings> ReadSettingsAsync(CancellationToken stoppingToken)
    {
        if (!_settingsDirty && _cachedSettings is { } cached) return cached;

        using var scope = _scopes.CreateScope();
        _cachedSettings = (await scope.ServiceProvider.GetRequiredService<ISettingsRepository>().GetAsync(stoppingToken)).Monitoring;
        _settingsDirty = false;
        return _cachedSettings;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "A connection probe round failed")]
    private partial void LogRoundFailed(Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "The connection looks down since {Since}")]
    private partial void LogConnectionLost(DateTime since);

    [LoggerMessage(Level = LogLevel.Information, Message = "The connection is back after {Seconds}s")]
    private partial void LogConnectionRestored(double seconds);

    [LoggerMessage(Level = LogLevel.Information, Message = "Running a speedtest after the connection came back")]
    private partial void LogTestingAfterReconnect();

    [LoggerMessage(Level = LogLevel.Warning, Message = "The speedtest after reconnect failed")]
    private partial void LogReconnectTestFailed(Exception exception);
}
