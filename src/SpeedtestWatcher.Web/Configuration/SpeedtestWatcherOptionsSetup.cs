using System.Globalization;
using Microsoft.Extensions.Options;
using SpeedtestWatcher.Application.Configuration;

namespace SpeedtestWatcher.Web.Configuration;

public sealed class SpeedtestWatcherOptionsSetup : IConfigureOptions<SpeedtestWatcherOptions>
{
    public const string PortVariable = "PORT";
    public const string DataDirectoryVariable = "DATA_DIRECTORY";
    public const string BinDirectoryVariable = "BIN_DIRECTORY";
    public const string DisableAuthVariable = "DISABLE_AUTH";
    public const string DisableUpdateCheckVariable = "DISABLE_UPDATE_CHECK";
    public const string RunTestOnStartupVariable = "RUN_TEST_ON_STARTUP";
    public const string ProbeTargetsVariable = "PROBE_TARGETS";
    public const string OptimalPingVariable = "OPTIMAL_PING";
    public const string OptimalDownloadVariable = "OPTIMAL_DOWNLOAD";
    public const string OptimalUploadVariable = "OPTIMAL_UPLOAD";
    public const string MaxPacketLossVariable = "MAX_PACKET_LOSS";
    public const string MaxBufferbloatVariable = "MAX_BUFFERBLOAT";
    public const string RateLimitErrorsVariable = "RATE_LIMIT_ERRORS";
    public const string MonthlyDataCapGbVariable = "MONTHLY_DATA_CAP_GB";
    public const string TrustedProxiesVariable = "TRUSTED_PROXIES";
    public const string DefaultIntegrationsVariable = "DEFAULT_INTEGRATIONS";
    public const string DefaultIntegrationsFileVariable = "DEFAULT_INTEGRATIONS_FILE";
    public const string DefaultLanguageVariable = "DEFAULT_LANGUAGE";

    private readonly IConfiguration _configuration;

    public SpeedtestWatcherOptionsSetup(IConfiguration configuration)
    {
        _configuration = configuration;
    }

    public static SpeedtestWatcherOptions Read(IConfiguration configuration)
    {
        var options = new SpeedtestWatcherOptions();
        new SpeedtestWatcherOptionsSetup(configuration).Configure(options);
        return options;
    }

    public void Configure(SpeedtestWatcherOptions options)
    {
        if (int.TryParse(Value(PortVariable), NumberStyles.Integer, CultureInfo.InvariantCulture, out var port)) options.Port = port;
        options.DataDirectory = Path.GetFullPath(Value(DataDirectoryVariable) ?? options.DataDirectory);
        options.BinDirectory = Path.GetFullPath(Value(BinDirectoryVariable) ?? options.BinDirectory);
        options.DisableAuth = IsSwitchedOn(Value(DisableAuthVariable));
        if (Value(DisableUpdateCheckVariable) is { } disableUpdateCheck)
            options.DisableUpdateCheck = IsSwitchedOn(disableUpdateCheck);
        options.RunTestOnStartup = IsSwitchedOn(Value(RunTestOnStartupVariable));
        options.ProbeTargets = Value(ProbeTargetsVariable);
        options.OptimalPing = Value(OptimalPingVariable);
        options.OptimalDownload = Value(OptimalDownloadVariable);
        options.OptimalUpload = Value(OptimalUploadVariable);
        options.MaxPacketLoss = Value(MaxPacketLossVariable);
        options.MaxBufferbloat = Value(MaxBufferbloatVariable);
        options.RateLimitErrors = Value(RateLimitErrorsVariable);
        options.MonthlyDataCapGb = Value(MonthlyDataCapGbVariable);
        options.TrustedProxies = Value(TrustedProxiesVariable);
        options.DefaultIntegrationsJson = Value(DefaultIntegrationsVariable);
        options.DefaultIntegrationsFile = Value(DefaultIntegrationsFileVariable) is { } file ? Path.GetFullPath(file) : null;
        options.DefaultLanguage = SupportedLanguages.Normalize(Value(DefaultLanguageVariable));
    }

    private string? Value(string variable) =>
        _configuration[variable] is { } value && !string.IsNullOrWhiteSpace(value) ? value.Trim() : null;

    private static bool IsSwitchedOn(string? value) =>
        value?.ToLowerInvariant() is "true" or "1" or "yes";
}
