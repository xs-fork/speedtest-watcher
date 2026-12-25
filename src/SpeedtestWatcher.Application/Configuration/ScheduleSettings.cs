using System.Globalization;
using System.Text.RegularExpressions;
using Cronos;

namespace SpeedtestWatcher.Application.Configuration;

public sealed partial record ScheduleSettings(string Cron, bool RandomOffset, string? UnhealthyCron = null, double? MonthlyDataCapGb = null)
{
    private const int MostRunsCounted = 50_000;

    public bool HasUnhealthySchedule => !string.IsNullOrWhiteSpace(UnhealthyCron);

    public DateTime? NextRunAfter(DateTime utc, bool unhealthy = false)
    {
        var cron = CronFor(unhealthy);
        var from = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        return TryParseFixedInterval(cron, out var interval)
            ? from.Add(interval)
            : Parse(cron).GetNextOccurrence(from, TimeZoneInfo.Utc);
    }

    public int RunsIn(TimeSpan window, DateTime utc)
    {
        var schedule = Parse(Cron);
        var until = DateTime.SpecifyKind(utc, DateTimeKind.Utc).Add(window);
        var at = DateTime.SpecifyKind(utc, DateTimeKind.Utc);
        var runs = 0;

        while (runs < MostRunsCounted && schedule.GetNextOccurrence(at, TimeZoneInfo.Utc) is { } next && next <= until)
        {
            runs++;
            at = next;
        }

        return runs;
    }

    public static bool TryParseFixedInterval(string cron, out TimeSpan interval)
    {
        var trimmed = cron.Trim();
        switch (trimmed)
        {
            case "0 * * * *":
                interval = TimeSpan.FromHours(1);
                return true;
            case "0 0,3,6,9,12,15,18,21 * * *":
                interval = TimeSpan.FromHours(3);
                return true;
            case "0 0,6,12,18 * * *":
                interval = TimeSpan.FromHours(6);
                return true;
            case "0,30 * * * *":
                interval = TimeSpan.FromMinutes(30);
                return true;
        }

        if (EveryMinutesPattern().Match(trimmed) is { Success: true } minutesMatch
            && int.TryParse(minutesMatch.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var minutes)
            && minutes is >= 2 and <= 59)
        {
            interval = TimeSpan.FromMinutes(minutes);
            return true;
        }

        if (EveryHoursPattern().Match(trimmed) is { Success: true } hoursMatch
            && int.TryParse(hoursMatch.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var hours)
            && hours is >= 1 and <= 23)
        {
            interval = TimeSpan.FromHours(hours);
            return true;
        }

        interval = default;
        return false;
    }

    private string CronFor(bool unhealthy) => unhealthy && HasUnhealthySchedule ? UnhealthyCron! : Cron;

    private static CronExpression Parse(string cron) => CronExpression.Parse(cron, CronFormat.Standard);

    [GeneratedRegex(@"^\*/([0-9]{1,2})\s+\*\s+\*\s+\*\s+\*$")]
    private static partial Regex EveryMinutesPattern();

    [GeneratedRegex(@"^0\s+\*/([0-9]{1,2})\s+\*\s+\*\s+\*$")]
    private static partial Regex EveryHoursPattern();
}
