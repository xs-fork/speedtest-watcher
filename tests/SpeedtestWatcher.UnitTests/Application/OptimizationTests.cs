using System.IO.Compression;
using System.Net;
using System.Text;
using SpeedtestWatcher.Application.Configuration;
using SpeedtestWatcher.Application.Enums;
using SpeedtestWatcher.Application.Models;
using SpeedtestWatcher.Application.Models.Entities;
using SpeedtestWatcher.Application.Models.Events;
using SpeedtestWatcher.Application.Services;
using SpeedtestWatcher.Application.Utils;
using SpeedtestWatcher.TestSupport;

namespace SpeedtestWatcher.UnitTests.Application;

public sealed class OptimizationTests
{
    [Theory]
    [InlineData("203.0.113.10", true)]
    [InlineData("100.64.0.0/10", true)]
    [InlineData("2001:db8::/32", true)]
    [InlineData("not-an-ip", false)]
    [InlineData("100.64.0.0/99", false)]
    public void IpRuleValidatesExactIpsAndCidrSubnets(string rule, bool expected)
    {
        Assert.Equal(expected, IpRule.IsValid(rule));
    }

    [Fact]
    public void IpRuleMatchesCidrRangesAndExactIps()
    {
        string[] rules = ["100.64.0.0/10", "203.0.113.5", "2001:db8::/32"];

        Assert.True(IpRule.MatchesAny(rules, "100.64.12.34"));
        Assert.True(IpRule.MatchesAny(rules, "203.0.113.5"));
        Assert.True(IpRule.MatchesAny(rules, "2001:db8:abcd::1"));
        Assert.False(IpRule.MatchesAny(rules, "198.51.100.1"));
    }

    [Fact]
    public void OutageTrackerResumeDownAllowsRecoveryAfterRestart()
    {
        var tracker = new OutageTracker();
        var settings = new MonitoringSettings(true, [], 15, 3, 2, false);

        tracker.ResumeDown();
        Assert.Equal(ConnectionHealth.Down, tracker.Health);
        Assert.Equal(ConnectionChange.None, tracker.Record(true, settings));
        Assert.Equal(ConnectionChange.CameUp, tracker.Record(true, settings));
        Assert.Equal(ConnectionHealth.Up, tracker.Health);
    }

    [Fact]
    public void StatisticsComputesPercentilesServerAveragesAndHandlesZeroSpan()
    {
        var at = new DateTime(2026, 9, 16, 12, 0, 0, DateTimeKind.Utc);
        var rows = new List<Speedtest>
        {
            new() { ServerId = 1, ServerName = "Alpha", ServerHost = "a.example", Ping = 10, Download = 100, Upload = 50, Status = TestStatus.Completed, Healthy = true, Created = at },
            new() { ServerId = 1, ServerName = "Alpha", ServerHost = "a.example", Ping = 20, Download = 200, Upload = 60, Status = TestStatus.Completed, Healthy = false, Created = at },
            new() { ServerId = 2, ServerName = "Beta", ServerHost = "b.example", Ping = 30, Download = 300, Upload = 70, Status = TestStatus.Completed, Healthy = true, Created = at }
        };

        var range = new StatisticsRange("2026-09-16", "2026-09-16", at, at, TimeZoneInfo.Utc);
        var stats = StatisticsService.Compute(rows, range);

        Assert.NotNull(stats.Download);
        Assert.Equal(200, stats.Download.P50);
        Assert.Equal(290, stats.Download.P95);
        Assert.NotNull(stats.ServerAverages);
        Assert.Equal(2, stats.ServerAverages.Count);
        Assert.Equal("Alpha", stats.ServerAverages[0].ServerName);
        Assert.Equal(2, stats.ServerAverages[0].Count);
        Assert.Equal(50.0, stats.ServerAverages[0].HealthyRate);
        Assert.Equal(3, stats.ChartPoints.Count);
    }

    [Fact]
    public async Task DataBackupFileTransparentlyDecompressesGzipStreams()
    {
        const string Json = """{"version":1,"speedtests":[{"download":500,"upload":100,"ping":10,"created":"2026-09-16T08:00:00Z"}]}""";
        using var compressed = new MemoryStream();
        await using (var gzip = new GZipStream(compressed, CompressionLevel.Fastest, leaveOpen: true))
        {
            await gzip.WriteAsync(Encoding.UTF8.GetBytes(Json), TestContext.Current.CancellationToken);
        }

        compressed.Position = 0;
        var parsed = await DataBackupFile.ParseStreamAsync(compressed, TestContext.Current.CancellationToken);

        Assert.NotNull(parsed);
        var row = Assert.Single(parsed.Speedtests);
        Assert.Equal(500, row.Download);
    }

    [Fact]
    public async Task DeferredConnectionLostAlertIsReplayedWhenConnectionRestores()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        var handler = new RecordingHandler { ResponseStatus = HttpStatusCode.ServiceUnavailable };
        var repo = new InMemoryIntegrations([new IntegrationData { Id = "wh1", Name = "webhook", Data = """{"url":"https://localhost/hook","send_connection_lost":true,"send_connection_restored":true}""" }]);
        var dispatcher = TestIntegrations.Dispatcher(repo, handler);

        await dispatcher.PublishAsync(new ConnectionLost(DateTime.UtcNow.AddMinutes(-2)), cancellationToken);
        Assert.Single(handler.Requests);

        handler.ResponseStatus = HttpStatusCode.OK;
        await dispatcher.PublishAsync(new ConnectionRestored(DateTime.UtcNow, TimeSpan.FromMinutes(2)), cancellationToken);

        Assert.Equal(3, handler.Requests.Count);
        Assert.Contains("connection_lost", handler.Requests[1].Body, StringComparison.OrdinalIgnoreCase);
        Assert.Contains("connection_restored", handler.Requests[2].Body, StringComparison.OrdinalIgnoreCase);
    }
}
