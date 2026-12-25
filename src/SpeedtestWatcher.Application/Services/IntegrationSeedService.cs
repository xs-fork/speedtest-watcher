using System.Globalization;
using System.Text.Json;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using SpeedtestWatcher.Application.Configuration;
using SpeedtestWatcher.Application.Models.Entities;
using SpeedtestWatcher.Application.Repositories.Interfaces;
using SpeedtestWatcher.Application.Services.Interfaces;
using SpeedtestWatcher.Application.Utils;

namespace SpeedtestWatcher.Application.Services;

internal sealed partial class IntegrationSeedService : IIntegrationSeedService
{
    private readonly IIntegrationRepository _integrations;
    private readonly IIntegrationDispatchService _dispatcher;
    private readonly SpeedtestWatcherOptions _options;
    private readonly ILogger<IntegrationSeedService> _logger;

    public IntegrationSeedService(
        IIntegrationRepository integrations,
        IIntegrationDispatchService dispatcher,
        IOptions<SpeedtestWatcherOptions> options,
        ILogger<IntegrationSeedService> logger)
    {
        _integrations = integrations;
        _dispatcher = dispatcher;
        _options = options.Value;
        _logger = logger;
    }

    public async Task SeedDefaultsAsync(bool force = false, CancellationToken cancellationToken = default)
    {
        if (!_options.HasDefaultIntegrations)
        {
            if (force) DeleteMarker();
            return;
        }

        if (!force)
        {
            if (File.Exists(_options.IntegrationsSeedMarkerPath)) return;
            if ((await _integrations.ListAllAsync(cancellationToken)).Count > 0) return;
        }

        var rawJson = await ReadRawJsonAsync(cancellationToken);
        if (rawJson == null) return;

        var (parsed, seeded) = await ApplyJsonAsync(rawJson, cancellationToken);
        if (!parsed) return;

        await WriteMarkerAsync(cancellationToken);

        if (seeded > 0) LogSeeded(seeded);
    }

    private async Task<string?> ReadRawJsonAsync(CancellationToken cancellationToken)
    {
        if (!string.IsNullOrWhiteSpace(_options.DefaultIntegrationsFile))
        {
            try
            {
                return await File.ReadAllTextAsync(_options.DefaultIntegrationsFile, cancellationToken);
            }
            catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
            {
                LogFileUnreadable(ex, _options.DefaultIntegrationsFile);
                return null;
            }
        }

        return _options.DefaultIntegrationsJson;
    }

    private async Task<(bool Parsed, int Seeded)> ApplyJsonAsync(string rawJson, CancellationToken cancellationToken)
    {
        var normalized = UnwrapSingleQuotes(rawJson);

        JsonDocument document;
        try
        {
            document = JsonDocument.Parse(normalized);
        }
        catch (JsonException ex)
        {
            LogInvalidJson(ex);
            return (false, 0);
        }

        using (document)
        {
            if (document.RootElement.ValueKind != JsonValueKind.Array)
            {
                LogExpectedArray();
                return (false, 0);
            }

            var seeded = 0;
            foreach (var entry in document.RootElement.EnumerateArray())
            {
                if (await SeedEntryAsync(entry, cancellationToken)) seeded++;
            }

            return (true, seeded);
        }
    }

    private static string UnwrapSingleQuotes(string text)
    {
        var trimmed = text.Trim();
        return trimmed.Length >= 2 && trimmed[0] == '\'' && trimmed[^1] == '\''
            ? trimmed[1..^1].Trim()
            : trimmed;
    }

    private async Task<bool> SeedEntryAsync(JsonElement entry, CancellationToken cancellationToken)
    {
        if (entry.ValueKind != JsonValueKind.Object)
        {
            LogEntrySkipped("entry must be a JSON object");
            return false;
        }

        var name = StringProperty(entry, "name");
        if (string.IsNullOrWhiteSpace(name) || !_dispatcher.Schemas.TryGetValue(name, out var schema))
        {
            LogEntrySkipped($"unknown integration type '{name ?? ""}'");
            return false;
        }

        if (!TryReadSettings(entry, out var settings))
        {
            LogEntrySkipped($"invalid 'data' for integration '{name}'");
            return false;
        }

        if (IntegrationSettingsRules.ProblemWith(schema, settings, settings.Keys) is { } problem)
        {
            LogEntrySkipped($"integration '{name}': {problem}");
            return false;
        }

        var dataJson = JsonSerializer.Serialize(settings);
        if (schema.Fields.Any(field => field.Name == HealthyAgainToggle.Key))
            dataJson = HealthyAgainToggle.FollowUnhealthy(dataJson);

        var displayName = StringProperty(entry, "displayName") ?? schema.Title;
        var id = StringProperty(entry, "id");
        if (!string.IsNullOrWhiteSpace(id))
        {
            await _integrations.UpsertAsync(new IntegrationData
            {
                Id = id,
                Name = schema.Name,
                DisplayName = displayName,
                Data = dataJson
            }, cancellationToken);
        }
        else
        {
            await _integrations.CreateAsync(schema.Name, displayName, dataJson, cancellationToken);
        }

        return true;
    }

    private static bool TryReadSettings(JsonElement entry, out Dictionary<string, JsonElement> settings)
    {
        settings = [];
        if (!TryGetPropertyIgnoreCase(entry, "data", out var data) || data.ValueKind is JsonValueKind.Null or JsonValueKind.Undefined)
            return true;

        if (data.ValueKind == JsonValueKind.Object)
        {
            foreach (var property in data.EnumerateObject())
                settings[property.Name] = property.Value.Clone();
            return true;
        }

        if (data.ValueKind == JsonValueKind.String && data.GetString() is { } text)
        {
            try
            {
                using var parsed = JsonDocument.Parse(text);
                if (parsed.RootElement.ValueKind != JsonValueKind.Object) return false;

                foreach (var property in parsed.RootElement.EnumerateObject())
                    settings[property.Name] = property.Value.Clone();
                return true;
            }
            catch (JsonException)
            {
                return false;
            }
        }

        return false;
    }

    private static string? StringProperty(JsonElement element, string name) =>
        TryGetPropertyIgnoreCase(element, name, out var value) && value.ValueKind == JsonValueKind.String
            ? value.GetString()?.Trim()
            : null;

    private static bool TryGetPropertyIgnoreCase(JsonElement element, string name, out JsonElement value)
    {
        foreach (var property in element.EnumerateObject())
        {
            if (property.Name.Equals(name, StringComparison.OrdinalIgnoreCase))
            {
                value = property.Value;
                return true;
            }
        }

        value = default;
        return false;
    }

    private async Task WriteMarkerAsync(CancellationToken cancellationToken)
    {
        try
        {
            Directory.CreateDirectory(_options.DataDirectory);
            await File.WriteAllTextAsync(_options.IntegrationsSeedMarkerPath, DateTime.UtcNow.ToString("O", CultureInfo.InvariantCulture), cancellationToken);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LogMarkerWriteFailed(ex, _options.IntegrationsSeedMarkerPath);
        }
    }

    private void DeleteMarker()
    {
        if (!File.Exists(_options.IntegrationsSeedMarkerPath)) return;

        try
        {
            File.Delete(_options.IntegrationsSeedMarkerPath);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            LogMarkerDeleteFailed(ex, _options.IntegrationsSeedMarkerPath);
        }
    }

    [LoggerMessage(Level = LogLevel.Information, Message = "Seeded {Count} default integration(s) from environment configuration")]
    private partial void LogSeeded(int count);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Default integrations file {Path} couldn't be read")]
    private partial void LogFileUnreadable(Exception exception, string path);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Default integrations JSON couldn't be parsed")]
    private partial void LogInvalidJson(Exception exception);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Default integrations JSON must be a JSON array")]
    private partial void LogExpectedArray();

    [LoggerMessage(Level = LogLevel.Warning, Message = "Skipping default integration entry: {Reason}")]
    private partial void LogEntrySkipped(string reason);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not write integrations seed marker {Path}")]
    private partial void LogMarkerWriteFailed(Exception exception, string path);

    [LoggerMessage(Level = LogLevel.Warning, Message = "Could not remove integrations seed marker {Path}")]
    private partial void LogMarkerDeleteFailed(Exception exception, string path);
}
