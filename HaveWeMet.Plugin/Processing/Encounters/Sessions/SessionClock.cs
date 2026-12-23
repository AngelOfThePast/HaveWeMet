using System;

namespace HaveWeMet;

public static class SessionClock
{
    #region Fields

    private const long ResumeGapMilliseconds = 15 * 60 * 1000;

    #endregion

    #region Properties

    private static object Lock { get; } = new();
    private static long? Started { get; set; }
    private static bool StartsFresh { get; set; }

    public static long? Active
    {
        get
        {
            lock (Lock)
            {
                return Started;
            }
        }
    }

    #endregion

    #region Start and Stop

    public static long Current()
    {
        lock (Lock)
        {
            var now = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
            Started ??= StartsFresh ? now : RepositoryContext.EncounterRepository.LatestSessionSince(now - ResumeGapMilliseconds) ?? now;
            StartsFresh = false;
            return Started.Value;
        }
    }

    public static void End()
    {
        lock (Lock)
        {
            Started = null;
            StartsFresh = true;
        }
    }

    #endregion
}
