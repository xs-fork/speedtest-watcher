using Microsoft.Extensions.Logging;
using SpeedtestWatcher.Application.Configuration;
using SpeedtestWatcher.Application.Models;
using SpeedtestWatcher.Application.Services.Interfaces;
using SpeedtestWatcher.Application.Utils;

namespace SpeedtestWatcher.Application.Services;

internal partial class ConnectivityCheckService : IConnectivityCheckService
{
    private readonly IHttpClientFactory _httpClientFactory;
    private readonly ConnectionStateService _connection;
    private readonly ILogger<ConnectivityCheckService> _logger;

    public ConnectivityCheckService(IHttpClientFactory httpClientFactory, ConnectionStateService connection, ILogger<ConnectivityCheckService> logger)
    {
        _httpClientFactory = httpClientFactory;
        _connection = connection;
        _logger = logger;
    }

    public async Task<PreTestCheck> CheckAsync(PreTestCheckSettings settings, CancellationToken cancellationToken = default)
    {
        if (_connection.Current.IsDown) return new PreTestCheck(false, "No internet connection: the monitor has the line down");
        if (!settings.InternetCheckEnabled && settings.SkipIps.Count == 0) return PreTestCheck.Ok;

        var urls = settings.InternetCheckUrl
            .Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (urls.Length == 0) return new PreTestCheck(false, "No internet connection");

        string? publicIp = null;
        string? lastFailure = null;
        var client = _httpClientFactory.CreateClient();
        client.Timeout = TimeSpan.FromSeconds(10);

        foreach (var url in urls)
        {
            try
            {
                using var response = await client.GetAsync(url, cancellationToken);
                if (!response.IsSuccessStatusCode)
                {
                    lastFailure = $"No internet connection: {url} answered {(int)response.StatusCode}";
                    continue;
                }

                publicIp = (await response.Content.ReadAsStringAsync(cancellationToken)).Trim();
                lastFailure = null;
                break;
            }
            catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException or UriFormatException
                                       || (ex is TaskCanceledException && !cancellationToken.IsCancellationRequested))
            {
                LogCheckFailed(ex, url);
                lastFailure = "No internet connection";
            }
        }

        if (lastFailure != null) return new PreTestCheck(false, lastFailure);

        var resolvedIp = publicIp ?? string.Empty;
        if (settings.SkipIps.Count > 0 && resolvedIp.Length > 0 && IpRule.MatchesAny(settings.SkipIps, resolvedIp))
            return new PreTestCheck(false, $"Public IP {resolvedIp} is on the skip list", resolvedIp);

        return new PreTestCheck(true, null, resolvedIp.Length > 0 ? resolvedIp : null);
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Connectivity check against {Url} failed")]
    private partial void LogCheckFailed(Exception exception, string url);
}
