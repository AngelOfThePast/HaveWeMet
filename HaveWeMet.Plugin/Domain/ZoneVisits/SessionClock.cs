using System;

namespace HaveWeMet;

public static class SessionClock
{
    #region Fields

    private const long ResumeGapMilliseconds = 15 * 60 * 1000;
    private static readonly object Lock = new();
    private static long? Started;
    private static bool StartsFresh;

    #endregion

    #region Properties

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

    #region Methods

    public static long Current()
    {
        lock (Lock)
        {
            Started ??= StartsFresh ? Now() : ResumedSession() ?? Now();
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

    private static long? ResumedSession()
    {
        return RepositoryContext.EncounterRepository.LatestSessionSince(Now() - ResumeGapMilliseconds);
    }

    private static long Now()
    {
        return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    }

    #endregion
}
