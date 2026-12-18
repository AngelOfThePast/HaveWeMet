using System;
using System.Globalization;
using HaveWeMet.Domain;
using HaveWeMet.Windows.Helpers;

namespace HaveWeMet.Windows.Main.Components;

public static class SessionFormat
{
    #region Fields

    private const string CurrentSessionLabel = "Current Session";

    #endregion

    #region Methods

    public static bool IsCurrent(LoginSession session) => SessionClock.Active == session.Started;

    public static string Title(LoginSession session) => IsCurrent(session) ? CurrentSessionLabel : EncounterFormat.LocalTime(session.Started);

    public static string Length(LoginSession session) => EncounterFormat.Duration(session.Started, session.Ended);

    public static string Count(int count, string one, string many) => $"{count} {(count == 1 ? one : many)}";

    public static string Clock(long unixMs) =>
        DateTimeOffset.FromUnixTimeMilliseconds(unixMs).ToLocalTime().ToString("t", CultureInfo.CurrentCulture);

    #endregion
}
