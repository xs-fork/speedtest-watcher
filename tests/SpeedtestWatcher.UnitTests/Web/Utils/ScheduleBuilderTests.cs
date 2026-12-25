using SpeedtestWatcher.Web.Utils;

namespace SpeedtestWatcher.UnitTests.Web.Utils;

public sealed class ScheduleBuilderTests
{
    private static readonly TimeZoneInfo _shanghai = TimeZoneInfo.CreateCustomTimeZone("Asia/Shanghai", TimeSpan.FromHours(8), "CST", "CST");

    [Fact]
    public void MinutesAndHoursRoundTripCleanly()
    {
        var minutes = ScheduleBuilder.FromCron("*/20 * * * *", _shanghai);
        Assert.Equal((ScheduleFrequency.Minutes, 20), (minutes.Frequency, minutes.EveryMinutes));
        Assert.Equal("*/20 * * * *", ScheduleBuilder.ToCron(minutes, _shanghai));

        var hours = ScheduleBuilder.FromCron("23 */3 * * *", _shanghai);
        Assert.Equal((ScheduleFrequency.Hours, 3, 23), (hours.Frequency, hours.EveryHours, hours.AtMinute));
        Assert.Equal("23 */3 * * *", ScheduleBuilder.ToCron(hours, _shanghai));

        var everyHourOffset = ScheduleBuilder.FromCron("17 * * * *", _shanghai);
        Assert.Equal((ScheduleFrequency.Hours, 1, 17), (everyHourOffset.Frequency, everyHourOffset.EveryHours, everyHourOffset.AtMinute));
        Assert.Equal("17 * * * *", ScheduleBuilder.ToCron(everyHourOffset, _shanghai));
    }

    [Fact]
    public void DailyAndWeeklyConvertBetweenLocalTimeAndUtc()
    {
        // Local 02:30 UTC+8 -> UTC 18:30 previous day
        var dailyCron = ScheduleBuilder.ToCron(new ScheduleDraft(ScheduleFrequency.Daily, AtHour: 2, AtMinute: 30), _shanghai);
        Assert.Equal("30 18 * * *", dailyCron);
        var parsedDaily = ScheduleBuilder.FromCron(dailyCron, _shanghai);
        Assert.Equal((ScheduleFrequency.Daily, 2, 30), (parsedDaily.Frequency, parsedDaily.AtHour, parsedDaily.AtMinute));

        // Local Monday 01:15 UTC+8 -> UTC Sunday (0) 17:15
        var weeklyCron = ScheduleBuilder.ToCron(new ScheduleDraft(ScheduleFrequency.Weekly, AtHour: 1, AtMinute: 15, DayOfWeek: DayOfWeek.Monday), _shanghai);
        Assert.Equal("15 17 * * 0", weeklyCron);
        var parsedWeekly = ScheduleBuilder.FromCron(weeklyCron, _shanghai);
        Assert.Equal((ScheduleFrequency.Weekly, DayOfWeek.Monday, 1, 15), (parsedWeekly.Frequency, parsedWeekly.DayOfWeek, parsedWeekly.AtHour, parsedWeekly.AtMinute));
    }

    [Fact]
    public void ComplexCronExpressionsFallBackToAdvancedMode()
    {
        var draft = ScheduleBuilder.FromCron("0 9,18 * * 1-5", _shanghai);

        Assert.Equal(ScheduleFrequency.Advanced, draft.Frequency);
        Assert.Equal("0 9,18 * * 1-5", ScheduleBuilder.ToCron(draft, _shanghai));
    }
}
