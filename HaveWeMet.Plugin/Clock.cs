using System;

namespace HaveWeMet;

public static class Clock
{
    #region Properties

    // The processing tests swap this out, so hours can pass in an instant.
    public static Func<long> Source { get; set; } = () => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

    public static long Now => Source();

    #endregion
}
