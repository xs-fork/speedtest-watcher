namespace SpeedtestWatcher.Application.Services.Interfaces;

public interface IIntegrationSeedService
{
    Task SeedDefaultsAsync(bool force = false, CancellationToken cancellationToken = default);
}
