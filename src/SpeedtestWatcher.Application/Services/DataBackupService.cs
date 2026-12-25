using System.IO.Compression;
using System.Text.Json;
using SpeedtestWatcher.Application.Resources;
using SpeedtestWatcher.Application.Models;
using SpeedtestWatcher.Application.Models.Dtos;
using SpeedtestWatcher.Application.Models.Entities;
using SpeedtestWatcher.Application.Repositories.Interfaces;
using SpeedtestWatcher.Application.Services.Interfaces;
using SpeedtestWatcher.Application.Utils;

namespace SpeedtestWatcher.Application.Services;

public sealed class DataBackupService
{
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    private readonly IDataBackupRepository _repository;
    private readonly ICurrentAccessService _access;

    public DataBackupService(IDataBackupRepository repository, ICurrentAccessService access)
    {
        _repository = repository;
        _access = access;
    }

    public bool CanExport => _access.HasFullAccess;

    public async Task<OperationResult<ExportFile>> ExportAsync(bool compress = false, CancellationToken cancellationToken = default)
    {
        if (!_access.HasFullAccess) return OperationResult.Denied();

        using var buffer = new MemoryStream();
        await WriteExportCoreAsync(buffer, compress, cancellationToken);

        return OperationResult.Ok(new ExportFile(
            buffer.ToArray(),
            compress ? "application/gzip" : "application/json",
            compress ? "speedtest-watcher-data.json.gz" : "speedtest-watcher-data.json"));
    }

    public Task<OperationResult<ExportFile>> ExportAsync(CancellationToken cancellationToken) =>
        ExportAsync(compress: false, cancellationToken);

    public async Task<OperationResult> WriteExportAsync(Stream destination, bool compress = false, CancellationToken cancellationToken = default)
    {
        if (!_access.HasFullAccess) return OperationResult.Denied();

        await WriteExportCoreAsync(destination, compress, cancellationToken);
        return OperationResult.Ok();
    }

    private async Task WriteExportCoreAsync(Stream destination, bool compress, CancellationToken cancellationToken)
    {
        Stream target = compress ? new GZipStream(destination, CompressionLevel.Optimal, leaveOpen: true) : destination;
        try
        {
            await using var writer = new Utf8JsonWriter(target);
            writer.WriteStartObject();
            writer.WriteNumber("version", DataBackupDto.CurrentVersion);
            writer.WriteString("exportedAt", DateTime.UtcNow);

            writer.WritePropertyName("speedtests");
            writer.WriteStartArray();
            await foreach (var test in _repository.StreamAllSpeedtestsAsync().WithCancellation(cancellationToken))
            {
                JsonSerializer.Serialize(writer, SpeedtestImportRow.From(test), _jsonOptions);
            }
            writer.WriteEndArray();

            writer.WritePropertyName("outages");
            writer.WriteStartArray();
            await foreach (var outage in _repository.StreamAllOutagesAsync().WithCancellation(cancellationToken))
            {
                JsonSerializer.Serialize(writer, new DataBackupOutageRow { StartedAt = outage.StartedAt, EndedAt = outage.EndedAt }, _jsonOptions);
            }
            writer.WriteEndArray();

            writer.WritePropertyName("watchSessions");
            writer.WriteStartArray();
            await foreach (var session in _repository.StreamAllWatchSessionsAsync().WithCancellation(cancellationToken))
            {
                JsonSerializer.Serialize(writer, new DataBackupWatchSessionRow { StartedAt = session.StartedAt, LastSeenAt = session.LastSeenAt }, _jsonOptions);
            }
            writer.WriteEndArray();

            writer.WritePropertyName("probeRounds");
            writer.WriteStartArray();
            await foreach (var round in _repository.StreamAllProbeRoundsAsync().WithCancellation(cancellationToken))
            {
                JsonSerializer.Serialize(writer, new DataBackupProbeRoundRow
                {
                    At = round.At,
                    Passed = round.Passed,
                    Answered = round.Answered,
                    Asked = round.Asked,
                    FastestMilliseconds = round.FastestMilliseconds,
                    DuringTest = round.DuringTest
                }, _jsonOptions);
            }
            writer.WriteEndArray();

            writer.WriteEndObject();
            await writer.FlushAsync(cancellationToken);
        }
        finally
        {
            if (compress) await target.DisposeAsync();
        }
    }

    public async Task<OperationResult<DataImportResultDto>> ImportAsync(DataBackupDto? backup, CancellationToken cancellationToken = default)
    {
        if (!_access.HasFullAccess) return OperationResult.Denied();
        if (backup == null || backup.IsEmpty) return OperationResult.Invalid(ApplicationStrings.NoDataProvided);
        if (backup.Version != DataBackupDto.CurrentVersion)
            return OperationResult.Invalid(ApplicationStrings.Format(ApplicationStrings.DataBackupUnknownVersion, ProjectInfo.Name));
        if (backup.Speedtests.Any(row => row.Created == null)) return OperationResult.Invalid(ApplicationStrings.SpeedtestMissingCreated);

        var speedtests = backup.Speedtests.Select(row => row.ToSpeedtest()).ToList();
        var outages = backup.Outages
            .Where(row => row.EndedAt is { } endedAt && endedAt >= row.StartedAt)
            .Select(row => new Outage { StartedAt = row.StartedAt, EndedAt = row.EndedAt })
            .ToList();
        var watchSessions = backup.WatchSessions
            .Where(row => row.LastSeenAt >= row.StartedAt)
            .Select(row => new WatchSession { StartedAt = row.StartedAt, LastSeenAt = row.LastSeenAt })
            .ToList();
        var probeRounds = backup.ProbeRounds
            .Select(row => new ProbeRound
            {
                At = row.At,
                Passed = row.Passed,
                Answered = row.Answered,
                Asked = row.Asked,
                FastestMilliseconds = row.FastestMilliseconds,
                DuringTest = row.DuringTest
            })
            .ToList();

        var imported = await _repository.ImportAsync(speedtests, outages, watchSessions, probeRounds, cancellationToken);

        return OperationResult.Ok(new DataImportResultDto
        {
            Speedtests = imported.Speedtests,
            Outages = imported.Outages,
            WatchSessions = imported.WatchSessions,
            ProbeRounds = imported.ProbeRounds,
            Skipped = (backup.Speedtests.Count - imported.Speedtests)
                + (backup.Outages.Count - imported.Outages)
                + (backup.WatchSessions.Count - imported.WatchSessions)
                + (backup.ProbeRounds.Count - imported.ProbeRounds)
        });
    }

    public async Task<OperationResult> DeleteAllAsync(CancellationToken cancellationToken = default)
    {
        if (!_access.HasFullAccess) return OperationResult.Denied();

        await _repository.DeleteAllAsync(cancellationToken);
        return OperationResult.Ok();
    }
}
