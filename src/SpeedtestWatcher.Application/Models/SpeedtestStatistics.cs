using SpeedtestWatcher.Application.Models.Dtos;

namespace SpeedtestWatcher.Application.Models;

public sealed record SpeedtestStatistics(
    TestsCountDto Tests,
    MetricStatsDto<int>? Ping,
    MetricStatsDto<double>? Jitter,
    MetricStatsDto<double>? Download,
    MetricStatsDto<double>? Upload,
    MetricStatsDto<double>? PacketLoss,
    MetricStatsDto<double>? BufferbloatDown,
    MetricStatsDto<double>? BufferbloatUp,
    MetricStatsDto<int>? Time,
    IReadOnlyList<ChartPoint> ChartPoints,
    IReadOnlyList<HourlyAverageDto> HourlyAverages,
    ConsistencyDto Consistency,
    long DataUsedBytes,
    int RawDataPoints,
    bool Downsampled,
    DateRangeDto DateRange,
    IReadOnlyList<ServerAverageDto>? ServerAverages = null);
