using Microsoft.Extensions.Logging.Abstractions;
using SpeedtestWatcher.Application.Configuration;
using SpeedtestWatcher.Application.Enums;
using SpeedtestWatcher.Application.Models;
using SpeedtestWatcher.Application.Services;
using SpeedtestWatcher.Application.Services.Interfaces;

namespace SpeedtestWatcher.UnitTests.Application.Services;

public class ServerSelectionServiceTests
{
    private static readonly string[] _allowList = ["1", "2"];

    private readonly ServerSelectionService _serverSelection = new(new NearbyServers(), NullLogger<ServerSelectionService>.Instance);

    [Theory]
    [InlineData(ServerMode.Auto, null)]
    [InlineData(ServerMode.Pinned, "7")]
    public async Task AutomaticLeavesTheChoiceToTheProviderAndPinnedUsesTheSavedServer(ServerMode mode, string? expected)
    {
        Assert.Equal(expected, await _serverSelection.SelectAsync(Settings(mode, ServerListMode.Allow, "7", ["1", "2"]), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AnAllowListIsChosenFrom()
    {
        var chosen = await _serverSelection.SelectAsync(Settings(ServerMode.Random, ServerListMode.Allow, null, ["1", "2"]), TestContext.Current.CancellationToken);

        Assert.Contains(chosen, _allowList);
    }

    [Fact]
    public async Task ADenyListIsLeftOutOfTheNearbyServers()
    {
        var chosen = await _serverSelection.SelectAsync(Settings(ServerMode.Random, ServerListMode.Deny, null, ["10", "11"]), TestContext.Current.CancellationToken);

        Assert.Equal("12", chosen);
    }

    [Fact]
    public async Task WithNothingToChooseFromTheProviderDecides()
    {
        Assert.Null(await _serverSelection.SelectAsync(Settings(ServerMode.Random, ServerListMode.Allow, null, []), TestContext.Current.CancellationToken));
    }

    [Fact]
    public async Task AutomaticRetryFallsBackToNextNearestServersInOrder()
    {
        var settings = Settings(ServerMode.Auto, ServerListMode.Allow, null, []);
        var ct = TestContext.Current.CancellationToken;

        var firstRetry = await _serverSelection.SelectAsync(settings, new HashSet<string>(StringComparer.Ordinal), retryAttempt: 1, ct);
        Assert.Equal("11", firstRetry);

        var secondRetry = await _serverSelection.SelectAsync(settings, new HashSet<string>(StringComparer.Ordinal) { "11" }, retryAttempt: 2, ct);
        Assert.Equal("12", secondRetry);
    }

    [Fact]
    public async Task RandomRetryAvoidsPreviouslyFailedServers()
    {
        var settings = Settings(ServerMode.Random, ServerListMode.Allow, null, ["1", "2"]);
        var chosen = await _serverSelection.SelectAsync(settings, new HashSet<string>(StringComparer.Ordinal) { "1" }, retryAttempt: 1, TestContext.Current.CancellationToken);

        Assert.Equal("2", chosen);
    }

    private static ProviderSettings Settings(ServerMode mode, ServerListMode listMode, string? pinnedId, IReadOnlyList<string> listed) =>
        new(SpeedtestProvider.Ookla, null, null, mode, listMode, new ServerChoice(pinnedId, listed), new ServerChoice(null, []), [], []);

    private sealed class NearbyServers : IServerListService
    {
        public Task<IReadOnlyList<ServerInfo>?> GetServersAsync(SpeedtestProvider provider, CancellationToken cancellationToken = default) =>
            Task.FromResult<IReadOnlyList<ServerInfo>?>([
                new ServerInfo("12", "C", Distance: 30),
                new ServerInfo("10", "A", Distance: 5),
                new ServerInfo("11", "B", Distance: 15)
            ]);
    }
}
