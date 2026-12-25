using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;
using SpeedtestWatcher.Application.Configuration;
using SpeedtestWatcher.Application.Repositories;
using SpeedtestWatcher.Application.Services;
using SpeedtestWatcher.IntegrationTests.Fixtures;
using SpeedtestWatcher.TestSupport;

namespace SpeedtestWatcher.IntegrationTests.Application.Services;

public sealed class EnvironmentDefaultsTests : IDisposable
{
    private readonly TestDatabase _database = new();
    private readonly string _dataDirectory = Path.Combine(Path.GetTempPath(), "speedtest-watcher-env-defaults", Guid.NewGuid().ToString("N"));

    [Fact]
    public async Task EnvironmentDefaultsSeedNewDatabaseAndPreserveLaterUserChanges()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var options = Options.Create(new SpeedtestWatcherOptions
        {
            DataDirectory = _dataDirectory,
            ProbeTargets = "223.5.5.5, 119.29.29.29, 114.114.114.114:53",
            OptimalPing = "12",
            OptimalDownload = "500",
            OptimalUpload = "80",
            MaxPacketLoss = "1",
            MaxBufferbloat = "45"
        });

        await using (var db = _database.NewContext())
        {
            var repository = new SettingsRepository(db, options);
            await repository.InsertDefaultsAsync(cancellationToken);

            var initial = await repository.GetAsync(cancellationToken);
            Assert.Equal(["223.5.5.5:443", "119.29.29.29:443", "114.114.114.114:53"], initial.Monitoring.Targets.Select(target => target.ToString()));
            Assert.Equal(new TargetSettings(12, 500, 80, 1, 45), initial.Targets);

            var saved = await repository.SaveAsync(new Dictionary<string, string>
            {
                ["monitoringTargets"] = "1.1.1.1:443,8.8.8.8:443,9.9.9.9:443",
                ["ping"] = "20",
                ["download"] = "300"
            }, cancellationToken);
            Assert.True(saved.Succeeded);
        }

        await using (var db = _database.NewContext())
        {
            var repository = new SettingsRepository(db, options);
            await repository.InsertDefaultsAsync(cancellationToken);

            var afterRestart = await repository.GetAsync(cancellationToken);
            Assert.Equal(["1.1.1.1:443", "8.8.8.8:443", "9.9.9.9:443"], afterRestart.Monitoring.Targets.Select(target => target.ToString()));
            Assert.Equal(new TargetSettings(20, 300, 80, 1, 45), afterRestart.Targets);

            await repository.ResetToDefaultsAsync(cancellationToken);
            var afterReset = await repository.GetAsync(cancellationToken);
            Assert.Equal(["223.5.5.5:443", "119.29.29.29:443", "114.114.114.114:53"], afterReset.Monitoring.Targets.Select(target => target.ToString()));
            Assert.Equal(new TargetSettings(12, 500, 80, 1, 45), afterReset.Targets);
        }
    }

    [Fact]
    public async Task DefaultIntegrationsAreSeededOnceAndRespectUserEditsAndDeletions()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var options = Options.Create(new SpeedtestWatcherOptions
        {
            DataDirectory = _dataDirectory,
            DefaultIntegrationsJson = """
                [
                  {
                    "name": "webhook",
                    "displayName": "Env Hook",
                    "data": { "url": "https://example.com/hook", "send_connection_lost": true }
                  },
                  {
                    "name": "unknown-type",
                    "displayName": "Bad",
                    "data": {}
                  }
                ]
                """
        });

        await using (var db = _database.NewContext())
        {
            var repository = new IntegrationRepository(db);
            var seeder = CreateSeeder(repository, options);

            await seeder.SeedDefaultsAsync(cancellationToken: cancellationToken);

            var seeded = await repository.ListAllAsync(cancellationToken);
            var hook = Assert.Single(seeded);
            Assert.Equal("webhook", hook.Name);
            Assert.Equal("Env Hook", hook.DisplayName);
            Assert.Contains("https://example.com/hook", hook.Data, StringComparison.Ordinal);

            Assert.True(await repository.DeleteAsync(hook.Id, cancellationToken));
        }

        await using (var db = _database.NewContext())
        {
            var repository = new IntegrationRepository(db);
            var seeder = CreateSeeder(repository, options);

            await seeder.SeedDefaultsAsync(cancellationToken: cancellationToken);
            Assert.Empty(await repository.ListAllAsync(cancellationToken));

            await seeder.SeedDefaultsAsync(force: true, cancellationToken: cancellationToken);
            Assert.Single(await repository.ListAllAsync(cancellationToken));
        }
    }

    [Fact]
    public async Task DefaultIntegrationsFileTakesPrecedenceOverInlineJson()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        Directory.CreateDirectory(_dataDirectory);
        var filePath = Path.Combine(_dataDirectory, "integrations.json");
        await File.WriteAllTextAsync(filePath, """
            [
              {
                "name": "webhook",
                "displayName": "File Hook",
                "data": "{\"url\":\"https://file.example/hook\",\"send_finished\":true}"
              }
            ]
            """, cancellationToken);

        var options = Options.Create(new SpeedtestWatcherOptions
        {
            DataDirectory = _dataDirectory,
            DefaultIntegrationsFile = filePath,
            DefaultIntegrationsJson = """[{"name":"webhook","displayName":"Inline Hook","data":{"url":"https://inline.example/hook"}}]"""
        });

        await using var db = _database.NewContext();
        var repository = new IntegrationRepository(db);
        var seeder = CreateSeeder(repository, options);

        await seeder.SeedDefaultsAsync(cancellationToken: cancellationToken);

        var hook = Assert.Single(await repository.ListAllAsync(cancellationToken));
        Assert.Equal("File Hook", hook.DisplayName);
        Assert.Contains("https://file.example/hook", hook.Data, StringComparison.Ordinal);
    }

    [Fact]
    public async Task SingleQuotedComposeJsonIsAcceptedAndInvalidJsonDoesNotWriteMarker()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var invalidOptions = Options.Create(new SpeedtestWatcherOptions
        {
            DataDirectory = _dataDirectory,
            DefaultIntegrationsJson = "not-json"
        });

        await using (var db = _database.NewContext())
        {
            var repository = new IntegrationRepository(db);
            await CreateSeeder(repository, invalidOptions).SeedDefaultsAsync(cancellationToken: cancellationToken);
            Assert.False(File.Exists(invalidOptions.Value.IntegrationsSeedMarkerPath));
        }

        var quotedOptions = Options.Create(new SpeedtestWatcherOptions
        {
            DataDirectory = _dataDirectory,
            DefaultIntegrationsJson = "'[{\"name\":\"webhook\",\"displayName\":\"DingTalk\",\"data\":{\"url\":\"http://dingtalk-proxy:5217/\",\"send_connection_lost\":true}}]'"
        });

        await using (var db = _database.NewContext())
        {
            var repository = new IntegrationRepository(db);
            await CreateSeeder(repository, quotedOptions).SeedDefaultsAsync(cancellationToken: cancellationToken);

            var hook = Assert.Single(await repository.ListAllAsync(cancellationToken));
            Assert.Equal("DingTalk", hook.DisplayName);
            Assert.Contains("http://dingtalk-proxy:5217/", hook.Data, StringComparison.Ordinal);
        }
    }

    private static IntegrationSeedService CreateSeeder(IntegrationRepository repository, IOptions<SpeedtestWatcherOptions> options) =>
        new(repository, TestIntegrations.Dispatcher(repository, new RecordingHandler()), options, NullLogger<IntegrationSeedService>.Instance);

    public void Dispose()
    {
        _database.Dispose();
        if (Directory.Exists(_dataDirectory)) Directory.Delete(_dataDirectory, recursive: true);
    }
}
