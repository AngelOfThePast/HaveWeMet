using System;
using System.Globalization;

namespace HaveWeMet;

public static class EncounterFormat
{
    #region Properties

    public static string[] YearDisplayLabels => [Language.HideYear, Language.ShowYear, Language.ShowOtherYears];

    public static string[] DateOrderLabels => [Language.MonthDayYear, Language.DayMonthYear, Language.YearMonthDay];

    public static string[] TimeDisplayLabels => [Language.TwelveHourTime, Language.TwentyFourHourTime, Language.HourOnlyTime];

    #endregion

    #region Answers

    public static string LocalTimeRange(long started_ms, long ended_ms)
    {
        var started = LocalTime(started_ms);
        var ended = LocalTime(ended_ms);
        if (started == ended)
        {
            return started;
        }

        var startDate = DateTimeOffset.FromUnixTimeMilliseconds(started_ms).LocalDateTime.Date;
        var endTime = DateTimeOffset.FromUnixTimeMilliseconds(ended_ms).LocalDateTime;
        var timePattern = TimePattern(ServiceContext.ConfigService.GetConfig().TimeDisplay);
        return startDate == endTime.Date ? $"{started} - {endTime.ToString(timePattern, CultureInfo.InvariantCulture)}" : $"{started} - {ended}";
    }

    public static string LocalTime(long unix_ms)
    {
        var config = ServiceContext.ConfigService.GetConfig();
        var local = DateTimeOffset.FromUnixTimeMilliseconds(unix_ms).LocalDateTime;
        var pattern = $"{DatePattern(config.DateOrder, ShowsYear(config.DateYearDisplay, local))} {TimePattern(config.TimeDisplay)}";
        return local.ToString(pattern, CultureInfo.InvariantCulture);
    }

    private static bool ShowsYear(DateYearDisplay display, DateTime date)
    {
        return display switch
        {
            DateYearDisplay.Hidden => false,
            DateYearDisplay.Shown => true,
            _ => date.Year != DateTime.Now.Year,
        };
    }

    private static string DatePattern(DateOrder order, bool show_year)
    {
        return order switch
        {
            DateOrder.DayMonthYear => show_year ? "dd/MM/yyyy" : "dd/MM",
            DateOrder.YearMonthDay => show_year ? "yyyy/MM/dd" : "MM/dd",
            _ => show_year ? "MM/dd/yyyy" : "MM/dd",
        };
    }

    private static string TimePattern(TimeDisplay display)
    {
        return display switch
        {
            TimeDisplay.TwentyFourHour => "HH:mm",
            TimeDisplay.HourOnly => "HH",
            _ => "h:mm tt",
        };
    }

    public static string Duration(long started_ms, long ended_ms)
    {
        var finishedMs = ended_ms == 0 ? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() : ended_ms;
        return (finishedMs - started_ms).ToDuration();
    }

    #endregion
}
