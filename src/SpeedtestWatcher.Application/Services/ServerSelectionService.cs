using Microsoft.Extensions.Logging;
using SpeedtestWatcher.Application.Configuration;
using SpeedtestWatcher.Application.Enums;
using SpeedtestWatcher.Application.Services.Interfaces;

namespace SpeedtestWatcher.Application.Services;

public sealed partial class ServerSelectionService
{
    private readonly IServerListService _serverLists;
    private readonly ILogger<ServerSelectionService> _logger;

    public ServerSelectionService(IServerListService serverLists, ILogger<ServerSelectionService> logger)
    {
        _serverLists = serverLists;
        _logger = logger;
    }

    public Task<string?> SelectAsync(ProviderSettings settings, CancellationToken cancellationToken = default) =>
        SelectAsync(settings, excludedServerIds: null, retryAttempt: 0, cancellationToken);

    public async Task<string?> SelectAsync(
        ProviderSettings settings,
        IReadOnlySet<string>? excludedServerIds,
        int retryAttempt = 0,
        CancellationToken cancellationToken = default)
    {
        if (settings.ServersFor(settings.Selected) is not { } servers) return null;

        return settings.ServerMode switch
        {
            ServerMode.Pinned => servers.PinnedId,
            ServerMode.Random => await RandomServerAsync(settings, servers, excludedServerIds, cancellationToken),
            _ => retryAttempt > 0 ? await NextNearestServerAsync(settings, excludedServerIds, cancellationToken) : null
        };
    }

    private async Task<string?> RandomServerAsync(
        ProviderSettings settings,
        ServerChoice servers,
        IReadOnlySet<string>? excludedServerIds,
        CancellationToken cancellationToken)
    {
        IReadOnlyList<string> candidates = settings.ServerListMode == ServerListMode.Deny
            ? (await _serverLists.GetServersAsync(settings.Selected, cancellationToken) ?? [])
                .Select(server => server.Id)
                .Where(id => !servers.ListedIds.Contains(id))
                .ToList()
            : servers.ListedIds;

        if (candidates.Count == 0)
        {
            LogNoServers(settings.Selected);
            return null;
        }

        if (excludedServerIds is { Count: > 0 })
        {
            var untried = candidates.Where(id => !excludedServerIds.Contains(id)).ToList();
            if (untried.Count > 0) candidates = untried;
        }

        return candidates[Random.Shared.Next(candidates.Count)];
    }

    private async Task<string?> NextNearestServerAsync(
        ProviderSettings settings,
        IReadOnlySet<string>? excludedServerIds,
        CancellationToken cancellationToken)
    {
        var nearby = await _serverLists.GetServersAsync(settings.Selected, cancellationToken);
        if (nearby is not { Count: > 0 }) return null;

        var ordered = nearby.OrderBy(server => server.Distance ?? double.MaxValue).ToList();
        var startIndex = excludedServerIds != null && excludedServerIds.Contains(ordered[0].Id) ? 0 : 1;
        var candidate = ordered
            .Skip(startIndex)
            .FirstOrDefault(server => excludedServerIds == null || !excludedServerIds.Contains(server.Id));

        return candidate?.Id;
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "No {Provider} servers to choose from; letting the provider decide")]
    private partial void LogNoServers(SpeedtestProvider provider);
}
