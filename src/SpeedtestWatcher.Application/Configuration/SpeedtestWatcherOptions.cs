using SpeedtestWatcher.Application.Models;

namespace SpeedtestWatcher.Application.Configuration;

public sealed class SpeedtestWatcherOptions
{
    public int Port { get; set; } = 2003;

    public string DataDirectory { get; set; } = "data";

    public string BinDirectory { get; set; } = "bin";

    public bool DisableAuth { get; set; }

    public bool DisableUpdateCheck { get; set; } = true;

    public bool RunTestOnStartup { get; set; }

    public string? ProbeTargets { get; set; }

    public string? OptimalPing { get; set; }

    public string? OptimalDownload { get; set; }

    public string? OptimalUpload { get; set; }

    public string? MaxPacketLoss { get; set; }

    public string? MaxBufferbloat { get; set; }

    public string? RateLimitErrors { get; set; }

    public string? MonthlyDataCapGb { get; set; }

    public string? TrustedProxies { get; set; }

    public string? DefaultIntegrationsJson { get; set; }

    public string? DefaultIntegrationsFile { get; set; }

    public string DefaultLanguage { get; set; } = SupportedLanguages.DefaultCode;

    public string DatabasePath => Path.Combine(DataDirectory, "storage.db");

    public string ServersDirectory => Path.Combine(DataDirectory, "servers");

    public string KeysDirectory => Path.Combine(DataDirectory, "keys");

    public string IntegrationsSeedMarkerPath => Path.Combine(DataDirectory, ".integrations-seeded");

    public bool HasDefaultIntegrations =>
        !string.IsNullOrWhiteSpace(DefaultIntegrationsFile) || !string.IsNullOrWhiteSpace(DefaultIntegrationsJson);

    public string? ConfiguredDefault(string key) => key switch
    {
        "monitoringTargets" => NormalizeTargets(ProbeTargets),
        "ping" => OptimalPing,
        "download" => OptimalDownload,
        "upload" => OptimalUpload,
        "maxPacketLoss" => MaxPacketLoss,
        "maxBufferbloat" => MaxBufferbloat,
        "rateLimitErrors" => RateLimitErrors,
        "monthlyDataCapGb" => MonthlyDataCapGb,
        _ => null
    };

    public string EffectiveDefault(SettingDefinition definition) =>
        ConfiguredDefault(definition.Key) is { } configured && definition.ProblemWith(configured) == null
            ? configured
            : definition.Default;

    public string EffectiveProbeTargets => EffectiveDefault(SettingDefinitions.Find("monitoringTargets")!);

    private static string? NormalizeTargets(string? value)
    {
        if (string.IsNullOrWhiteSpace(value)) return null;

        var parts = value.Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries);
        if (parts.Length == 0) return value.Trim();

        var parsed = parts.Select(part => ProbeTarget.Parse(part, MonitoringSettings.DefaultPort)).ToList();
        return parsed.All(target => target != null)
            ? string.Join(",", parsed.Select(target => target!.ToString()))
            : string.Join(",", parts);
    }
}
