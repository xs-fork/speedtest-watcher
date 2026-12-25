using Microsoft.Extensions.Logging;
using SpeedtestWatcher.Application.Resources;
using SpeedtestWatcher.Application.Enums;
using SpeedtestWatcher.Application.Models;
using SpeedtestWatcher.Application.Models.Dtos;
using SpeedtestWatcher.Application.Models.Entities;
using SpeedtestWatcher.Application.Models.Events;
using SpeedtestWatcher.Application.Repositories.Interfaces;
using SpeedtestWatcher.Application.Services.Interfaces;
using SpeedtestWatcher.Application.Services.Integrations.Interfaces;

namespace SpeedtestWatcher.Application.Services;

internal partial class IntegrationDispatchService : IIntegrationDispatchService
{
    private const int MaxConcurrentDispatches = 4;

    private readonly IIntegrationRepository _repository;
    private readonly Dictionary<string, IIntegrationTypeService> _integrations;
    private readonly HeartbeatScheduleService _heartbeats;
    private readonly DeferredIntegrationQueue _deferred;
    private readonly ILogger<IntegrationDispatchService> _logger;

    public IntegrationDispatchService(
        IIntegrationRepository repository,
        IEnumerable<IIntegrationTypeService> integrations,
        HeartbeatScheduleService heartbeats,
        ILogger<IntegrationDispatchService> logger,
        DeferredIntegrationQueue? deferred = null)
    {
        _repository = repository;
        _heartbeats = heartbeats;
        _deferred = deferred ?? new DeferredIntegrationQueue();
        _logger = logger;

        var byName = new Dictionary<string, IIntegrationTypeService>(StringComparer.OrdinalIgnoreCase);
        foreach (var integration in integrations) byName[integration.Name] = integration;
        _integrations = byName;
        Schemas = byName.ToDictionary(pair => pair.Key, pair => pair.Value.Schema, StringComparer.OrdinalIgnoreCase);
    }

    public IReadOnlyDictionary<string, IntegrationTypeSchemaDto> Schemas { get; }

    public async Task PublishAsync(IntegrationEvent integrationEvent, CancellationToken cancellationToken = default)
    {
        var stored = await _repository.ListAllAsync(cancellationToken);
        if (stored.Count == 0) return;

        using var gate = new SemaphoreSlim(MaxConcurrentDispatches);
        var activityUpdates = new System.Collections.Concurrent.ConcurrentQueue<(string Id, bool Failed)>();

        await Task.WhenAll(stored.Select(async integration =>
        {
            await gate.WaitAsync(cancellationToken);
            try
            {
                var failed = await DispatchOneAsync(integration, integrationEvent, cancellationToken);
                if (failed.HasValue)
                {
                    activityUpdates.Enqueue((integration.Id, failed.Value));
                }
            }
            finally
            {
                gate.Release();
            }
        }));

        foreach (var (id, failed) in activityUpdates)
        {
            await _repository.UpdateActivityAsync(id, failed, cancellationToken);
        }
    }

    private async Task<bool?> DispatchOneAsync(IntegrationData integration, IntegrationEvent integrationEvent, CancellationToken cancellationToken)
    {
        var settings = IntegrationSettings.Parse(integration.Data);
        if (settings == null)
        {
            LogUnreadableSettings(integration.Name, integration.Id);
            return true;
        }

        if (integrationEvent is Heartbeat && !_heartbeats.IsDue(integration.Id, settings.GetInt("interval", 1))) return null;

        if (integrationEvent is ConnectionRestored)
        {
            foreach (var pending in _deferred.Drain(integration.Id))
            {
                try
                {
                    await HandleAsync(integration, pending, settings, cancellationToken);
                }
                catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
                {
                    LogDispatchFailed(ex, integration.Name, integration.Id);
                }
            }
        }

        try
        {
            var result = await HandleAsync(integration, integrationEvent, settings, cancellationToken);
            if (result.Outcome == IntegrationOutcome.NotApplicable) return null;

            if (result.Outcome == IntegrationOutcome.Failed)
            {
                LogIntegrationFailed(integration.Name, integration.Id, result.Error);
                if (integrationEvent is ConnectionLost) _deferred.Enqueue(integration.Id, integrationEvent);
            }

            return result.Outcome == IntegrationOutcome.Failed;
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            LogDispatchFailed(ex, integration.Name, integration.Id);
            if (integrationEvent is ConnectionLost) _deferred.Enqueue(integration.Id, integrationEvent);
            return true;
        }
    }

    public async Task<IntegrationResult> TestAsync(string name, string id, string settingsJson, Speedtest sample, CancellationToken cancellationToken = default)
    {
        if (!_integrations.TryGetValue(name, out var integration)) return UnknownType(name);
        if (IntegrationSettings.Parse(settingsJson) is not { } settings) return IntegrationResult.Failed(ApplicationStrings.IntegrationSettingsUnreadable);

        try
        {
            return await integration.SendTestAsync(new IntegrationContext(id, settings), sample, cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException || !cancellationToken.IsCancellationRequested)
        {
            LogSendTestFailed(ex, name, id);
            return IntegrationResult.Failed(ex.Message);
        }
    }

    private static IntegrationResult UnknownType(string name) => IntegrationResult.Failed(ApplicationStrings.Format(ApplicationStrings.IntegrationUnknownType, name));

    private Task<IntegrationResult> HandleAsync(IntegrationData integration, IntegrationEvent integrationEvent, IntegrationSettings settings, CancellationToken cancellationToken) =>
        _integrations.TryGetValue(integration.Name, out var handler)
            ? handler.HandleAsync(integrationEvent, new IntegrationContext(integration.Id, settings), cancellationToken)
            : Task.FromResult(UnknownType(integration.Name));

    [LoggerMessage(Level = LogLevel.Warning, Message = "Integration {Name} ({Id}) was not run because its saved settings can't be read")]
    private partial void LogUnreadableSettings(string name, string id);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Integration {Name} ({Id}) failed: {Error}")]
    private partial void LogIntegrationFailed(string name, string id, string? error);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Failed to dispatch integration {Name} ({Id})")]
    private partial void LogDispatchFailed(Exception exception, string name, string id);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Sending a test for integration {Name} ({Id}) failed")]
    private partial void LogSendTestFailed(Exception exception, string name, string id);
}
