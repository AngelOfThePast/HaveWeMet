using System;
using System.Globalization;
using HaveWeMet.Domain;
using HaveWeMet.Models;

namespace HaveWeMet.Windows.Helpers;

public static class EncounterFormat
{
    #region Fields

    public static readonly string[] YearDisplayLabels = ["Hide year", "Show year", "Show year if not this year"];
    public static readonly string[] DateOrderLabels = ["MM/DD/YYYY", "DD/MM/YYYY", "YYYY/MM/DD"];
    public static readonly string[] TimeDisplayLabels = ["h:mm AM/PM", "HH:mm", "HH"];

    #endregion

    #region Methods

    public static string LocalTime(long unixMs)
    {
        var config = ServiceContext.ConfigService.GetConfig();
        var local = DateTimeOffset.FromUnixTimeMilliseconds(unixMs).LocalDateTime;
        var pattern = $"{DatePattern(config.DateOrder, ShowsYear(config.DateYearDisplay, local))} {TimePattern(config.TimeDisplay)}";
        return local.ToString(pattern, CultureInfo.InvariantCulture);
    }

    public static string LocalTimeRange(long startedMs, long endedMs)
    {
        var started = LocalTime(startedMs);
        var ended = LocalTime(endedMs);
        if (started == ended)
        {
            return started;
        }

        var startDate = DateTimeOffset.FromUnixTimeMilliseconds(startedMs).LocalDateTime.Date;
        var end = DateTimeOffset.FromUnixTimeMilliseconds(endedMs).LocalDateTime;
        return startDate == end.Date ? $"{started} - {end.ToString(TimePattern(ServiceContext.ConfigService.GetConfig().TimeDisplay), CultureInfo.InvariantCulture)}" : $"{started} - {ended}";
    }

    public static string Duration(long startedMs, long endedMs)
    {
        var finishedMs = endedMs == 0 ? Now() : endedMs;
        return (finishedMs - startedMs).ToDuration();
    }

    private static bool ShowsYear(DateYearDisplay display, DateTime date) => display switch
    {
        DateYearDisplay.Hidden => false,
        DateYearDisplay.Shown => true,
        _ => date.Year != DateTime.Now.Year,
    };

    private static string DatePattern(DateOrder order, bool showYear) => order switch
    {
        DateOrder.DayMonthYear => showYear ? "dd/MM/yyyy" : "dd/MM",
        DateOrder.YearMonthDay => showYear ? "yyyy/MM/dd" : "MM/dd",
        _ => showYear ? "MM/dd/yyyy" : "MM/dd",
    };

    private static string TimePattern(TimeDisplay display) => display switch
    {
        TimeDisplay.TwentyFourHour => "HH:mm",
        TimeDisplay.HourOnly => "HH",
        _ => "h:mm tt",
    };

    private static long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    #endregion
}
