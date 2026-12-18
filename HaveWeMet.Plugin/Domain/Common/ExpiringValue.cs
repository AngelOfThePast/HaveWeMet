using System;

namespace HaveWeMet.Domain.Common;

public sealed class ExpiringValue<T>
{
    #region Fields

    private readonly Func<T> Read;
    private readonly long LifetimeMs;
    private readonly object Gate = new();
    private T? Value;
    private long ReadAt;

    #endregion

    #region Constructors

    public ExpiringValue(Func<T> read, long lifetimeMs)
    {
        Read = read;
        LifetimeMs = lifetimeMs;
    }

    #endregion

    #region Methods

    public T Get()
    {
        lock (Gate)
        {
            if (IsStale())
            {
                Value = Read();
                ReadAt = Environment.TickCount64;
            }

            return Value!;
        }
    }

    public void Invalidate()
    {
        lock (Gate)
        {
            ReadAt = 0;
        }
    }

    private bool IsStale() => ReadAt == 0 || Environment.TickCount64 - ReadAt >= LifetimeMs;

    #endregion
}
