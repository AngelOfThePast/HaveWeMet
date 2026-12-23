using System;
using System.Globalization;

namespace HaveWeMet;

public static class SessionFormat
{
    #region Answers

    public static bool IsCurrent(LoginSession session) => SessionClock.Active == session.Started;

    public static string Title(LoginSession session) => IsCurrent(session) ? Language.CurrentSession : EncounterFormat.LocalTime(session.Started);

    public static string Length(LoginSession session) => EncounterFormat.Duration(session.Started, session.Ended);

    public static string Clock(long unix_ms) => DateTimeOffset.FromUnixTimeMilliseconds(unix_ms).ToLocalTime().ToString("t", CultureInfo.CurrentCulture);

    #endregion
}
