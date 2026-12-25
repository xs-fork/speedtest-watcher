using Microsoft.EntityFrameworkCore;
using SpeedtestWatcher.Application.Data;
using SpeedtestWatcher.Application.Repositories.Interfaces;

namespace SpeedtestWatcher.Application.Repositories;

internal class StorageRepository : IStorageRepository
{
    private const string LogicalSizeQuery =
        "SELECT (SELECT page_count FROM pragma_page_count()) * (SELECT page_size FROM pragma_page_size()) AS Value";

    private readonly SpeedtestWatcherDbContext _db;

    public StorageRepository(SpeedtestWatcherDbContext db)
    {
        _db = db;
    }

    public Task<bool> CanConnectAsync(CancellationToken cancellationToken = default) =>
        _db.Database.CanConnectAsync(cancellationToken);

    public async Task<long> GetDatabaseSizeAsync(CancellationToken cancellationToken = default)
    {
        var sizes = await _db.Database.SqlQueryRaw<long>(LogicalSizeQuery).ToListAsync(cancellationToken);
        return sizes.Single();
    }

    public async Task ReclaimSpaceAsync(CancellationToken cancellationToken = default)
    {
        await _db.Database.ExecuteSqlRawAsync("PRAGMA wal_checkpoint(TRUNCATE);", cancellationToken);
        await _db.Database.ExecuteSqlRawAsync("VACUUM;", cancellationToken);
    }
}
