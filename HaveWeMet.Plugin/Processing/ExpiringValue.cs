using System;
using System.Threading;

namespace HaveWeMet;

public sealed class ExpiringValue<T>
{
    #region Properties

    private Func<T> Read { get; }
    private long LifetimeMs { get; }
    private Lock ValueLock { get; } = new();
    private T? Value { get; set; }
    private long ReadAt { get; set; }

    #endregion

    #region Constructors

    public ExpiringValue(Func<T> read, long lifetime_ms)
    {
        this.Read = read;
        this.LifetimeMs = lifetime_ms;
    }

    #endregion

    #region Get

    public T Get()
    {
        lock (this.ValueLock)
        {
            if (this.ReadAt == 0 || Environment.TickCount64 - this.ReadAt >= this.LifetimeMs)
            {
                this.Value = this.Read();
                this.ReadAt = Environment.TickCount64;
            }

            return this.Value!;
        }
    }

    public void Invalidate()
    {
        lock (this.ValueLock)
        {
            this.ReadAt = 0;
        }
    }

    #endregion
}
