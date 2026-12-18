using System;

namespace HaveWeMet;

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
        this.Read = read;
        this.LifetimeMs = lifetimeMs;
    }

    #endregion

    #region Methods

    public T Get()
    {
        lock (this.Gate)
        {
            if (this.IsStale())
            {
                this.Value = this.Read();
                this.ReadAt = Environment.TickCount64;
            }

            return this.Value!;
        }
    }

    public void Invalidate()
    {
        lock (this.Gate)
        {
            this.ReadAt = 0;
        }
    }

    private bool IsStale() => this.ReadAt == 0 || Environment.TickCount64 - this.ReadAt >= this.LifetimeMs;

    #endregion
}
