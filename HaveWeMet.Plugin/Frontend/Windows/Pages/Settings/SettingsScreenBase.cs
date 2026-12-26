using System;
using System.Threading;

namespace HaveWeMet;

public abstract class SettingsScreenBase : ScreenBase, IDisposable
{
    #region Properties

    private TimeSpan DebounceDelay { get; } = TimeSpan.FromMilliseconds(300);
    private Timer? DebounceTimer { get; set; }

    #endregion

    #region Events

    public event Action? OnPlayerConfigChanged;

    #endregion

    #region Actions

    public void Dispose()
    {
        this.DebounceTimer?.Dispose();
        GC.SuppressFinalize(this);
    }

    protected void NotifyConfigChanged()
    {
        this.DebounceTimer?.Dispose();
        this.DebounceTimer = new Timer(this.AfterChangesSettle, null, this.DebounceDelay, Timeout.InfiniteTimeSpan);
    }

    private void AfterChangesSettle(object? state)
    {
        SafeAction.Run(() => this.OnPlayerConfigChanged?.Invoke(), "Failed to apply changed player settings.");
    }

    #endregion
}
