using Microsoft.EntityFrameworkCore;
using SpeedtestWatcher.Application.Data;
using SpeedtestWatcher.Application.Enums;
using SpeedtestWatcher.Application.Models.Entities;
using SpeedtestWatcher.Application.Repositories.Interfaces;

namespace SpeedtestWatcher.Application.Repositories;

internal class SpeedtestRepository : ISpeedtestRepository
{
    private readonly SpeedtestWatcherDbContext _db;

    public SpeedtestRepository(SpeedtestWatcherDbContext db)
    {
        _db = db;
    }

    public async Task<int> CreateAsync(Speedtest test, CancellationToken cancellationToken = default)
    {
        _db.Speedtests.Add(test);
        await _db.SaveChangesAsync(cancellationToken);
        return test.Id;
    }

    public async Task<Speedtest?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _db.Speedtests.AsNoTracking().FirstOrDefaultAsync(t => t.Id == id, cancellationToken);
    }

    public async Task<Speedtest?> GetLatestAsync(CancellationToken cancellationToken = default)
    {
        return await _db.Speedtests
            .AsNoTracking()
            .OrderByDescending(t => t.Created)
            .ThenByDescending(t => t.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<Speedtest?> GetLatestCompletedAsync(CancellationToken cancellationToken = default)
    {
        return await _db.Speedtests
            .AsNoTracking()
            .Where(t => t.Status == TestStatus.Completed)
            .OrderByDescending(t => t.Created)
            .ThenByDescending(t => t.Id)
            .FirstOrDefaultAsync(cancellationToken);
    }

    public async Task<List<Speedtest>> ListTestsAsync(int? afterId, int limit, TestStatus? status = null, TestType? type = null, bool? healthy = null, CancellationToken cancellationToken = default)
    {
        var query = Filter(status, type, healthy);
        if (afterId is { } cursorId && cursorId > 0)
        {
            var cursorCreated = await _db.Speedtests
                .Where(t => t.Id == cursorId)
                .Select(t => (DateTime?)t.Created)
                .SingleOrDefaultAsync(cancellationToken);
            if (cursorCreated is not { } created) return [];

            query = query.Where(t => t.Created < created || (t.Created == created && t.Id < cursorId));
        }

        return await query
            .OrderByDescending(t => t.Created)
            .ThenByDescending(t => t.Id)
            .Take(limit > 0 ? limit : 10)
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Speedtest>> ListMatchingAsync(TestStatus? status, TestType? type, bool? healthy, IReadOnlyCollection<int>? ids = null, CancellationToken cancellationToken = default)
    {
        var query = Filter(status, type, healthy);
        if (ids != null)
        {
            query = query.Where(t => ids.Contains(t.Id));
        }

        return await query
            .OrderByDescending(t => t.Created)
            .ToListAsync(cancellationToken);
    }

    public Task<int> CountMatchingAsync(TestStatus? status, TestType? type, bool? healthy, CancellationToken cancellationToken = default) =>
        Filter(status, type, healthy).CountAsync(cancellationToken);

    private IQueryable<Speedtest> Filter(TestStatus? status, TestType? type, bool? healthy)
    {
        var query = _db.Speedtests.AsNoTracking();

        if (status is { } wantedStatus)
        {
            query = query.Where(t => t.Status == wantedStatus);
        }

        if (type is { } wantedType)
        {
            query = query.Where(t => t.Type == wantedType);
        }

        if (healthy.HasValue)
        {
            query = query.Where(t => t.Healthy == healthy.Value);
        }

        return query;
    }

    public async Task<List<Speedtest>> ListAllAsync(CancellationToken cancellationToken = default)
    {
        return await _db.Speedtests
            .AsNoTracking()
            .OrderByDescending(t => t.Created)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> DeleteByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        return await _db.Speedtests.Where(t => t.Id == id).ExecuteDeleteAsync(cancellationToken) > 0;
    }

    public async Task<bool> DeleteAllAsync(CancellationToken cancellationToken = default)
    {
        await _db.Database.ExecuteSqlRawAsync("DELETE FROM speedtests", cancellationToken);
        return true;
    }

    public async Task<int> RemoveOldTestsAsync(int retentionDays, CancellationToken cancellationToken = default)
    {
        if (retentionDays <= 0) return 0;

        var cutoff = DateTime.UtcNow.AddDays(-retentionDays);
        return await _db.Speedtests
            .Where(t => t.Created <= cutoff)
            .ExecuteDeleteAsync(cancellationToken);
    }

    public async Task<int> CountAsync(CancellationToken cancellationToken = default)
    {
        return await _db.Speedtests.CountAsync(cancellationToken);
    }

    public async Task<long> SumBytesSinceAsync(DateTime? sinceUtc, CancellationToken cancellationToken = default)
    {
        var tests = sinceUtc is { } since ? _db.Speedtests.Where(t => t.Created >= since) : _db.Speedtests;
        return await tests.SumAsync(t => (t.DownloadBytes ?? 0) + (t.UploadBytes ?? 0), cancellationToken);
    }

    public async Task<IReadOnlyList<long>> RecentRunBytesAsync(int count, CancellationToken cancellationToken = default)
    {
        return await _db.Speedtests
            .Where(t => t.Status == TestStatus.Completed && (t.DownloadBytes != null || t.UploadBytes != null))
            .OrderByDescending(t => t.Created)
            .ThenByDescending(t => t.Id)
            .Take(count)
            .Select(t => (t.DownloadBytes ?? 0) + (t.UploadBytes ?? 0))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<Speedtest>> ListCreatedBetweenAsync(DateTime fromUtc, DateTime toUtc, CancellationToken cancellationToken = default)
    {
        return await _db.Speedtests
            .AsNoTracking()
            .Where(t => t.Created >= fromUtc && t.Created <= toUtc)
            .OrderBy(t => t.Created)
            .ToListAsync(cancellationToken);
    }
}
