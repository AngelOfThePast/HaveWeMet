using System;
using System.Globalization;

namespace HaveWeMet;

public static class SessionFormat
{
    #region Fields

    private const string CurrentSessionLabel = "Current Session";

    #endregion

    #region Methods

    public static bool IsCurrent(LoginSession session) => SessionClock.Active == session.Started;

    public static string Title(LoginSession session) => IsCurrent(session) ? CurrentSessionLabel : EncounterFormat.LocalTime(session.Started);

    public static string Length(LoginSession session) => EncounterFormat.Duration(session.Started, session.Ended);

    public static string Count(int count, string singular, string plural)
    {
        return $"{count} {(count == 1 ? singular : plural)}";
    }

    public static string Clock(long unix_ms) => DateTimeOffset.FromUnixTimeMilliseconds(unix_ms).ToLocalTime().ToString("t", CultureInfo.CurrentCulture);

    #endregion
}
