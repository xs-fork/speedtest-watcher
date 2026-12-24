using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SpeedtestWatcher.Application.Resources;
using SpeedtestWatcher.Application.Configuration;
using SpeedtestWatcher.Application.Data;
using SpeedtestWatcher.Application.Models;
using SpeedtestWatcher.Application.Models.Entities;
using SpeedtestWatcher.Application.Repositories.Interfaces;

namespace SpeedtestWatcher.Application.Repositories;

internal partial class SettingsRepository : ISettingsRepository
{
    private readonly SpeedtestWatcherDbContext _db;
    private readonly SpeedtestWatcherOptions _options;
    private readonly ILogger<SettingsRepository> _logger;

    public SettingsRepository(
        SpeedtestWatcherDbContext db,
        IOptions<SpeedtestWatcherOptions>? options = null,
        ILogger<SettingsRepository>? logger = null)
    {
        _db = db;
        _options = options?.Value ?? new SpeedtestWatcherOptions();
        _logger = logger ?? NullLogger<SettingsRepository>.Instance;
    }

    public async Task<AppSettings> GetAsync(CancellationToken cancellationToken = default) =>
        AppSettings.From(await GetValuesAsync(cancellationToken));

    public async Task<IReadOnlyDictionary<string, string>> GetValuesAsync(CancellationToken cancellationToken = default)
    {
        var stored = await _db.Configs.AsNoTracking().ToDictionaryAsync(entry => entry.Key, entry => entry.Value, cancellationToken);
        return SettingDefinitions.All.ToDictionary(
            definition => definition.Key,
            definition => stored.TryGetValue(definition.Key, out var value) ? value : _options.EffectiveDefault(definition));
    }

    public Task<SettingsSaveResult> SaveAsync(IReadOnlyDictionary<string, string> changes, CancellationToken cancellationToken = default) =>
        WriteAsync(changes, definition => !definition.IsManagedOnSecurityTab, ApplicationStrings.SettingsOnSecurityTab, cancellationToken);

    public Task<SettingsSaveResult> SaveSignInAsync(IReadOnlyDictionary<string, string> changes, CancellationToken cancellationToken = default) =>
        WriteAsync(changes, definition => definition.IsManagedOnSecurityTab, ApplicationStrings.SettingsOnlySignIn, cancellationToken);

    public async Task InsertDefaultsAsync(CancellationToken cancellationToken = default)
    {
        var obsolete = await _db.Configs.Where(c => SettingDefinitions.ObsoleteKeys.Contains(c.Key)).ToListAsync(cancellationToken);
        _db.Configs.RemoveRange(obsolete);

        var existingKeys = (await _db.Configs.Select(c => c.Key).ToListAsync(cancellationToken)).ToHashSet();

        foreach (var definition in SettingDefinitions.All.Where(definition => !existingKeys.Contains(definition.Key)))
        {
            _db.Configs.Add(new ConfigEntry { Key = definition.Key, Value = DefaultValueFor(definition) });
        }

        await _db.SaveChangesAsync(cancellationToken);
    }

    public async Task ResetToDefaultsAsync(CancellationToken cancellationToken = default)
    {
        await _db.Database.ExecuteSqlRawAsync("DELETE FROM config", cancellationToken);
        await InsertDefaultsAsync(cancellationToken);
    }

    private string DefaultValueFor(SettingDefinition definition)
    {
        if (_options.ConfiguredDefault(definition.Key) is not { } configured) return definition.Default;
        if (definition.ProblemWith(configured) is { } problem)
        {
            LogInvalidDefault(definition.Key, problem);
            return definition.Default;
        }

        return configured;
    }

    [LoggerMessage(Level = LogLevel.Warning, Message = "Ignoring invalid environment default for setting {Key}: {Problem}")]
    private partial void LogInvalidDefault(string key, string problem);

    private async Task<SettingsSaveResult> WriteAsync(
        IReadOnlyDictionary<string, string> changes,
        Func<SettingDefinition, bool> changeableHere,
        string changedElsewhere,
        CancellationToken cancellationToken)
    {
        if (changes.Count == 0) return new SettingsSaveResult(ApplicationStrings.SettingsNoChanges);

        foreach (var (key, value) in changes)
        {
            if (SettingDefinitions.Find(key) is not { } definition) return new SettingsSaveResult(ApplicationStrings.Format(ApplicationStrings.SettingsUnknownKey, key));
            if (!changeableHere(definition)) return new SettingsSaveResult(changedElsewhere);
            if (definition.ProblemWith(value) is { } problem) return new SettingsSaveResult(problem);
        }

        var keys = changes.Keys.ToList();
        var stored = await _db.Configs.Where(entry => keys.Contains(entry.Key)).ToDictionaryAsync(entry => entry.Key, cancellationToken);
        foreach (var (key, value) in changes)
        {
            if (stored.TryGetValue(key, out var entry)) entry.Value = value;
            else _db.Configs.Add(new ConfigEntry { Key = key, Value = value });
        }

        await _db.SaveChangesAsync(cancellationToken);
        return SettingsSaveResult.Saved;
    }
}
