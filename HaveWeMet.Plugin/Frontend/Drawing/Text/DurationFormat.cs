using System.Linq;
using System.Collections.Generic;
using System;

namespace HaveWeMet;

public static class DurationFormat
{
    #region Answers

    public static string ToDuration(this long milliseconds)
    {
        var duration = TimeSpan.FromMilliseconds(milliseconds);
        var units = ShownUnits((duration.Days, Language.Days), (duration.Hours, Language.Hours), (duration.Minutes, Language.Minutes));
        return units.Count == 0 ? Language.LessThanMinute : string.Join(" ", units);
    }

    public static string ToTimeAgo(this long unix_milliseconds)
    {
        var elapsed = TimeSpan.FromMilliseconds(DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() - unix_milliseconds);
        var units = ShortUnits(elapsed.Duration());
        if (units.Count == 0)
        {
            return Language.Now;
        }

        return string.Format(elapsed > TimeSpan.Zero ? Language.Ago : Language.FromNow, string.Join(" ", units));
    }

    private static List<string> ShortUnits(TimeSpan duration)
    {
        return duration.Days > 0
            ? ShownUnits((duration.Days, Language.Days), (duration.Hours, Language.Hours))
            : ShownUnits((duration.Hours, Language.Hours), (duration.Hours > 0 ? 0 : duration.Minutes, Language.Minutes));
    }

    private static List<string> ShownUnits(params (int Amount, string Unit)[] units)
    {
        return units.Where(u => u.Amount > 0)
                    .Select(u => string.Format(u.Unit, u.Amount))
                    .ToList();
    }

    #endregion
}
