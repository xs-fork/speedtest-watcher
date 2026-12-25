using System.IO.Compression;
using System.Text;
using System.Text.Json;
using SpeedtestWatcher.Application.Models;
using SpeedtestWatcher.Application.Models.Dtos;

namespace SpeedtestWatcher.Application.Utils;

public static class DataBackupFile
{
    private static readonly JsonSerializerOptions _jsonOptions = new(JsonSerializerDefaults.Web);

    public static DataBackupDto? Parse(string json)
    {
        try
        {
            using var document = JsonDocument.Parse(json);
            return document.RootElement.ValueKind switch
            {
                JsonValueKind.Array => new DataBackupDto { Speedtests = JsonSerializer.Deserialize<List<SpeedtestImportRow>>(json, _jsonOptions) ?? [] },
                JsonValueKind.Object => JsonSerializer.Deserialize<DataBackupDto>(json, _jsonOptions),
                _ => null
            };
        }
        catch (JsonException)
        {
            return null;
        }
    }

    public static async Task<DataBackupDto?> ParseStreamAsync(Stream stream, CancellationToken cancellationToken = default)
    {
        try
        {
            using var buffered = new MemoryStream();
            await stream.CopyToAsync(buffered, cancellationToken);
            buffered.Position = 0;

            Stream jsonStream = buffered;
            var isGzip = buffered.Length >= 2 && buffered.GetBuffer()[0] == 0x1F && buffered.GetBuffer()[1] == 0x8B;
            if (isGzip)
            {
                jsonStream = new GZipStream(buffered, CompressionMode.Decompress, leaveOpen: true);
            }

            try
            {
                using var reader = new StreamReader(jsonStream, Encoding.UTF8, detectEncodingFromByteOrderMarks: true, leaveOpen: true);
                var json = await reader.ReadToEndAsync(cancellationToken);
                return Parse(json);
            }
            finally
            {
                if (isGzip) await jsonStream.DisposeAsync();
            }
        }
        catch (Exception ex) when (ex is InvalidDataException or JsonException or IOException)
        {
            return null;
        }
    }
}
