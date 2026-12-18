using System;
using System.Globalization;

namespace HaveWeMet;

public static class EncounterFormat
{
    #region Fields

    public static readonly string[] YearDisplayLabels = ["Hide year", "Show year", "Show year if not this year"];
    public static readonly string[] DateOrderLabels = ["MM/DD/YYYY", "DD/MM/YYYY", "YYYY/MM/DD"];
    public static readonly string[] TimeDisplayLabels = ["h:mm AM/PM", "HH:mm", "HH"];

    #endregion

    #region Methods

    public static string LocalTime(long unix_ms)
    {
        var config = ServiceContext.ConfigService.GetConfig();
        var local = DateTimeOffset.FromUnixTimeMilliseconds(unix_ms).LocalDateTime;
        var pattern = $"{DatePattern(config.DateOrder, ShowsYear(config.DateYearDisplay, local))} {TimePattern(config.TimeDisplay)}";
        return local.ToString(pattern, CultureInfo.InvariantCulture);
    }

    public static string LocalTimeRange(long started_ms, long ended_ms)
    {
        var started = LocalTime(started_ms);
        var ended = LocalTime(ended_ms);
        if (started == ended)
        {
            return started;
        }

        var startDate = DateTimeOffset.FromUnixTimeMilliseconds(started_ms).LocalDateTime.Date;
        var end = DateTimeOffset.FromUnixTimeMilliseconds(ended_ms).LocalDateTime;
        return startDate == end.Date ? $"{started} - {end.ToString(TimePattern(ServiceContext.ConfigService.GetConfig().TimeDisplay), CultureInfo.InvariantCulture)}" : $"{started} - {ended}";
    }

    public static string Duration(long started_ms, long ended_ms)
    {
        var finishedMs = ended_ms == 0 ? Now() : ended_ms;
        return (finishedMs - started_ms).ToDuration();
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

    private static long Now()
    {
        return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    }

    #endregion
}
