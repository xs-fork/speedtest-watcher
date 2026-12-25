using System.Globalization;
using System.Text.RegularExpressions;

namespace SpeedtestWatcher.Web.Utils;

public enum ScheduleFrequency
{
    Minutes,
    Hours,
    Daily,
    Weekly,
    Advanced
}

public sealed record ScheduleDraft(
    ScheduleFrequency Frequency,
    int EveryMinutes = 15,
    int EveryHours = 1,
    int AtMinute = 0,
    int AtHour = 8,
    DayOfWeek DayOfWeek = DayOfWeek.Monday,
    string AdvancedCron = "0 * * * *");

public static partial class ScheduleBuilder
{
    public static ScheduleDraft FromCron(string? cron, TimeZoneInfo localTimeZone)
    {
        var text = (cron ?? "").Trim();
        if (EveryMinutesPattern().Match(text) is { Success: true } minutesMatch
            && int.TryParse(minutesMatch.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var everyMinutes)
            && everyMinutes is >= 1 and <= 59)
        {
            return new ScheduleDraft(ScheduleFrequency.Minutes, EveryMinutes: everyMinutes, AdvancedCron: text);
        }

        if (EveryHourAtMinutePattern().Match(text) is { Success: true } everyHourMatch
            && int.TryParse(everyHourMatch.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var hourMinute)
            && hourMinute is >= 0 and <= 59)
        {
            return new ScheduleDraft(ScheduleFrequency.Hours, EveryHours: 1, AtMinute: hourMinute, AdvancedCron: text);
        }

        if (EveryNHoursPattern().Match(text) is { Success: true } everyNHoursMatch
            && int.TryParse(everyNHoursMatch.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var atMinute)
            && int.TryParse(everyNHoursMatch.Groups[2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var everyHours)
            && atMinute is >= 0 and <= 59
            && everyHours is >= 1 and <= 23)
        {
            return new ScheduleDraft(ScheduleFrequency.Hours, EveryHours: everyHours, AtMinute: atMinute, AdvancedCron: text);
        }

        if (DailyPattern().Match(text) is { Success: true } dailyMatch
            && int.TryParse(dailyMatch.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var dailyMinute)
            && int.TryParse(dailyMatch.Groups[2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var dailyHour)
            && dailyMinute is >= 0 and <= 59
            && dailyHour is >= 0 and <= 23)
        {
            var local = UtcToLocalReference(dailyHour, dailyMinute, DayOfWeek.Monday, localTimeZone);
            return new ScheduleDraft(ScheduleFrequency.Daily, AtHour: local.Hour, AtMinute: local.Minute, AdvancedCron: text);
        }

        if (WeeklyPattern().Match(text) is { Success: true } weeklyMatch
            && int.TryParse(weeklyMatch.Groups[1].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var weeklyMinute)
            && int.TryParse(weeklyMatch.Groups[2].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var weeklyHour)
            && int.TryParse(weeklyMatch.Groups[3].Value, NumberStyles.Integer, CultureInfo.InvariantCulture, out var rawDow)
            && weeklyMinute is >= 0 and <= 59
            && weeklyHour is >= 0 and <= 23
            && rawDow is >= 0 and <= 7)
        {
            var utcDay = (DayOfWeek)(rawDow == 7 ? 0 : rawDow);
            var local = UtcToLocalReference(weeklyHour, weeklyMinute, utcDay, localTimeZone);
            return new ScheduleDraft(ScheduleFrequency.Weekly, AtHour: local.Hour, AtMinute: local.Minute, DayOfWeek: local.DayOfWeek, AdvancedCron: text);
        }

        return new ScheduleDraft(ScheduleFrequency.Advanced, AdvancedCron: text);
    }

    public static string ToCron(ScheduleDraft draft, TimeZoneInfo localTimeZone) => draft.Frequency switch
    {
        ScheduleFrequency.Minutes => $"*/{Math.Clamp(draft.EveryMinutes, 1, 59).ToString(CultureInfo.InvariantCulture)} * * * *",
        ScheduleFrequency.Hours => Math.Clamp(draft.EveryHours, 1, 23) == 1
            ? $"{Math.Clamp(draft.AtMinute, 0, 59).ToString(CultureInfo.InvariantCulture)} * * * *"
            : $"{Math.Clamp(draft.AtMinute, 0, 59).ToString(CultureInfo.InvariantCulture)} */{Math.Clamp(draft.EveryHours, 1, 23).ToString(CultureInfo.InvariantCulture)} * * *",
        ScheduleFrequency.Daily => DailyCron(draft.AtHour, draft.AtMinute, localTimeZone),
        ScheduleFrequency.Weekly => WeeklyCron(draft.AtHour, draft.AtMinute, draft.DayOfWeek, localTimeZone),
        _ => draft.AdvancedCron.Trim()
    };

    private static string DailyCron(int localHour, int localMinute, TimeZoneInfo localTimeZone)
    {
        var utc = LocalToUtcReference(Math.Clamp(localHour, 0, 23), Math.Clamp(localMinute, 0, 59), DayOfWeek.Monday, localTimeZone);
        return $"{utc.Minute.ToString(CultureInfo.InvariantCulture)} {utc.Hour.ToString(CultureInfo.InvariantCulture)} * * *";
    }

    private static string WeeklyCron(int localHour, int localMinute, DayOfWeek localDay, TimeZoneInfo localTimeZone)
    {
        var utc = LocalToUtcReference(Math.Clamp(localHour, 0, 23), Math.Clamp(localMinute, 0, 59), localDay, localTimeZone);
        return $"{utc.Minute.ToString(CultureInfo.InvariantCulture)} {utc.Hour.ToString(CultureInfo.InvariantCulture)} * * {((int)utc.DayOfWeek).ToString(CultureInfo.InvariantCulture)}";
    }

    private static DateTime LocalToUtcReference(int hour, int minute, DayOfWeek day, TimeZoneInfo localTimeZone)
    {
        var referenceDay = ReferenceDay(day);
        var local = new DateTime(referenceDay.Year, referenceDay.Month, referenceDay.Day, hour, minute, 0, DateTimeKind.Unspecified);
        return TimeZoneInfo.ConvertTimeToUtc(local, localTimeZone);
    }

    private static DateTime UtcToLocalReference(int hour, int minute, DayOfWeek day, TimeZoneInfo localTimeZone)
    {
        var referenceDay = ReferenceDay(day);
        var utc = new DateTime(referenceDay.Year, referenceDay.Month, referenceDay.Day, hour, minute, 0, DateTimeKind.Utc);
        return TimeZoneInfo.ConvertTimeFromUtc(utc, localTimeZone);
    }

    // 2026-01-04 is a Sunday (DayOfWeek.Sunday == 0).
    private static DateOnly ReferenceDay(DayOfWeek day) => new(2026, 1, 4 + (int)day);

    [GeneratedRegex(@"^\*/([0-9]{1,2})\s+\*\s+\*\s+\*\s+\*$")]
    private static partial Regex EveryMinutesPattern();

    [GeneratedRegex(@"^([0-9]{1,2})\s+\*\s+\*\s+\*\s+\*$")]
    private static partial Regex EveryHourAtMinutePattern();

    [GeneratedRegex(@"^([0-9]{1,2})\s+\*/([0-9]{1,2})\s+\*\s+\*\s+\*$")]
    private static partial Regex EveryNHoursPattern();

    [GeneratedRegex(@"^([0-9]{1,2})\s+([0-9]{1,2})\s+\*\s+\*\s+\*$")]
    private static partial Regex DailyPattern();

    [GeneratedRegex(@"^([0-9]{1,2})\s+([0-9]{1,2})\s+\*\s+\*\s+([0-7])$")]
    private static partial Regex WeeklyPattern();
}
