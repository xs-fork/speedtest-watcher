using SpeedtestWatcher.Application.Models.Dtos;

namespace SpeedtestWatcher.Web.Contracts;

/// <summary>
/// Average readings of completed tests for a single server.
/// </summary>
public sealed record ServerAverageResponse
{
    /// <summary>
    /// The server identifier, or <c>0</c> when the provider does not assign one.
    /// </summary>
    public required int ServerId { get; init; }

    /// <summary>
    /// The server name, when reported.
    /// </summary>
    public required string? ServerName { get; init; }

    /// <summary>
    /// The server host, when reported.
    /// </summary>
    public required string? ServerHost { get; init; }

    /// <summary>
    /// How many completed tests ran against this server in the period.
    /// </summary>
    public required int Count { get; init; }

    /// <summary>
    /// Average download speed in Mbps.
    /// </summary>
    public required double Download { get; init; }

    /// <summary>
    /// Average upload speed in Mbps.
    /// </summary>
    public required double Upload { get; init; }

    /// <summary>
    /// Average ping in milliseconds.
    /// </summary>
    public required int Ping { get; init; }

    /// <summary>
    /// Percentage of judged tests against this server that met targets, or <c>null</c> when none were judged.
    /// </summary>
    public required double? HealthyRate { get; init; }

    public static ServerAverageResponse From(ServerAverageDto server) => new()
    {
        ServerId = server.ServerId,
        ServerName = server.ServerName,
        ServerHost = server.ServerHost,
        Count = server.Count,
        Download = server.Download,
        Upload = server.Upload,
        Ping = server.Ping,
        HealthyRate = server.HealthyRate
    };
}
