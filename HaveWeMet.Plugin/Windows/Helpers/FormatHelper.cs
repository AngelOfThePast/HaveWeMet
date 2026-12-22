using System;
using System.Collections.Generic;

namespace HaveWeMet;

public static class FormatHelper
{
    #region Methods

    public static string FormatFileSize(this long byte_count)
    {
        string[] sizes =
        [
            Language.Byte, Language.Kilobyte,
            Language.Megabyte, Language.Gigabyte,
            Language.Terabyte
        ];

        var order = 0;
        while (byte_count >= 1024 &&
               order < sizes.Length - 1)
        {
            order++;
            byte_count /= 1024;
        }

        return $"{byte_count:0.##} {sizes[order]}";
    }

    public static string ToDuration(this long milliseconds)
    {
        var parts = new List<string>();
        void Add(int val, string unit)
        {
            if (val > 0)
            {
                parts.Add($"{val}{unit}");
            }
        }

        var t = TimeSpan.FromMilliseconds(milliseconds);
        Add(t.Days, Language.Day);
        Add(t.Hours, Language.Hour);
        Add(t.Minutes, Language.Minute);
        var timeSpan = string.Join(" ", parts);
        return string.IsNullOrEmpty(timeSpan) ? $"< 1 {Language.Minute}" : timeSpan;
    }

    public static string ToTimeSpan(this long unix_milliseconds)
    {
        var currentTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        string timeSpan;
        if (currentTime > unix_milliseconds)
        {
            timeSpan = ConvertToShortTimeSpan(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - unix_milliseconds);
            return string.IsNullOrEmpty(timeSpan) ? Language.Now : $"{timeSpan} {Language.Ago}";
        }

        timeSpan = ConvertToShortTimeSpan(unix_milliseconds - DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        return string.IsNullOrEmpty(timeSpan) ? Language.Now : $"{timeSpan} {Language.FromNow}";
    }

    private static string ConvertToShortTimeSpan(long milliseconds)
    {
        var duration = TimeSpan.FromMilliseconds(milliseconds);
        if (duration.Days > 0)
        {
            return duration.Hours > 0 ? $"{duration.Days}{Language.Day} {duration.Hours}{Language.Hour}" : $"{duration.Days}{Language.Day}";
        }

        if (duration.Hours > 0)
        {
            return $"{duration.Hours}{Language.Hour}";
        }

        if (duration.Minutes > 0)
        {
            return $"{duration.Minutes}{Language.Minute}";
        }

        return string.Empty;
    }

    #endregion
}
