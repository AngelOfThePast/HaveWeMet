using System;
using HaveWeMet.Resource;

namespace HaveWeMet.Windows.Helpers;

public static class EncounterFormat
{
    public static string LocalTime(long unixMs) =>
        DateTimeOffset.FromUnixTimeMilliseconds(unixMs).LocalDateTime.ToString("g");

    public static string HoursAgo(long unixMs)
    {
        var elapsed = TimeSpan.FromMilliseconds(Math.Max(0, Now() - unixMs));
        var hours = (int)elapsed.TotalHours;
        return hours < 1 ? $"<1{Language.Hour} {Language.Ago}" : $"{hours}{Language.Hour} {Language.Ago}";
    }

    public static string Duration(long startedMs, long endedMs)
    {
        var finishedMs = endedMs == 0 ? Now() : endedMs;
        return (finishedMs - startedMs).ToDuration();
    }

    private static long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
}
