using System.Net;
using Microsoft.Extensions.Options;
using Microsoft.Extensions.Time.Testing;
using SpeedtestWatcher.Application.Configuration;
using SpeedtestWatcher.TestSupport;
using SpeedtestWatcher.Application.Services;

namespace SpeedtestWatcher.UnitTests.Application.Services;

public sealed class GitHubReleaseServiceTests : IDisposable
{
    private readonly FakeTimeProvider _time = new(new DateTimeOffset(2026, 9, 22, 12, 0, 0, TimeSpan.Zero));
    private readonly RecordingHandler _handler = new() { ResponseBody = """{"tag_name":"v1.4.0"}""" };
    private readonly RecordingLogger<GitHubReleaseService> _logger = new();
    private readonly GitHubReleaseService _releases;

    public GitHubReleaseServiceTests()
    {
        _releases = new GitHubReleaseService(new StubHttpClientFactory(_handler), _time, _logger);
    }

    [Fact]
    public async Task TheAnswerIsReusedForSixHours()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        Assert.Equal("1.4.0", await _releases.GetLatestVersionAsync(cancellationToken));
        _time.Advance(GitHubReleaseService.AnswerLifetime - TimeSpan.FromMinutes(1));
        Assert.Equal("1.4.0", await _releases.GetLatestVersionAsync(cancellationToken));
        Assert.Single(_handler.Requests);

        _time.Advance(TimeSpan.FromMinutes(1));
        await _releases.GetLatestVersionAsync(cancellationToken);
        Assert.Equal(2, _handler.Requests.Count);
    }

    [Fact]
    public async Task ARefusalIsNotRetriedForAnHourAndTheLastKnownVersionIsKept()
    {
        var cancellationToken = TestContext.Current.CancellationToken;
        await _releases.GetLatestVersionAsync(cancellationToken);
        _time.Advance(GitHubReleaseService.AnswerLifetime);
        _handler.ResponseStatus = HttpStatusCode.Forbidden;

        Assert.Equal("1.4.0", await _releases.GetLatestVersionAsync(cancellationToken));
        _time.Advance(GitHubReleaseService.FailureLifetime - TimeSpan.FromMinutes(1));
        Assert.Equal("1.4.0", await _releases.GetLatestVersionAsync(cancellationToken));

        Assert.Equal(2, _handler.Requests.Count);
        Assert.Single(_logger.Warnings);

        _time.Advance(TimeSpan.FromMinutes(1));
        await _releases.GetLatestVersionAsync(cancellationToken);
        Assert.Equal(3, _handler.Requests.Count);
    }

    [Fact]
    public async Task ANetworkFailureBeforeAnyAnswerGivesNoVersion()
    {
        _handler.Failure = new HttpRequestException("No route to host");

        Assert.Null(await _releases.GetLatestVersionAsync(TestContext.Current.CancellationToken));
        Assert.Single(_logger.Warnings);
    }

    [Fact]
    public async Task TabsAskingAtTheSameTimeShareOneRequest()
    {
        var cancellationToken = TestContext.Current.CancellationToken;

        var answers = await Task.WhenAll(Enumerable.Range(0, 5).Select(_ => _releases.GetLatestVersionAsync(cancellationToken)));

        Assert.All(answers, answer => Assert.Equal("1.4.0", answer));
        Assert.Single(_handler.Requests);
    }

    [Fact]
    public async Task DisabledUpdateCheckMakesNoRequests()
    {
        using var disabled = new GitHubReleaseService(
            new StubHttpClientFactory(_handler),
            _time,
            _logger,
            Options.Create(new SpeedtestWatcherOptions { DisableUpdateCheck = true }));

        Assert.Null(await disabled.GetLatestVersionAsync(TestContext.Current.CancellationToken));
        Assert.Empty(_handler.Requests);
        Assert.Empty(_logger.Warnings);
    }

    public void Dispose() => _releases.Dispose();
}
