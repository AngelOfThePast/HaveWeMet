using System;
using System.Threading;

namespace HaveWeMet;

public abstract class ConfigViewComponent : ViewComponent, IDisposable
{
    #region Fields

    private readonly TimeSpan DebounceDelay = TimeSpan.FromMilliseconds(300);
    private Timer? DebounceTimer;
    public event Action OnPlayerConfigChanged = null!;

    #endregion

    #region Methods

    public void Dispose()
    {
        this.DisposeDebounceTimer();
        GC.SuppressFinalize(this);
    }

    protected void NotifyConfigChanged()
    {
        this.ResetDebounceTimer();
        this.DebounceTimer = new Timer(this.DebounceCallback, null, this.DebounceDelay, Timeout.InfiniteTimeSpan);
    }

    private void DisposeDebounceTimer()
    {
        this.DebounceTimer?.Dispose();
    }

    private void ResetDebounceTimer()
    {
        this.DisposeDebounceTimer();
    }

    private void DebounceCallback(object? state)
    {
        this.OnPlayerConfigChanged();
    }

    #endregion
}
