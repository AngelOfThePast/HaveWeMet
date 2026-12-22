using System;
using System.Collections.Concurrent;
using System.Threading;

namespace HaveWeMet;

public abstract class CacheServiceBase<T> : IDisposable
{
    #region Fields

    private readonly ReaderWriterLockSlim ResetLock = new ();
    private volatile bool IsResettingCache;
    protected ConcurrentDictionary<int, T> Cache = null!;

    #endregion

    #region Methods

    public void Dispose()
    {
        this.ResetLock.Dispose();
        GC.SuppressFinalize(this);
    }

    protected void ExecuteReloadCache(Action custom_action)
    {
        if (this.IsResettingCache)
        {
            Plugin.PluginLog.Verbose("A cache reset is already in progress. Ignoring this request.");
            return;
        }

        custom_action.Invoke();
        this.IsResettingCache = false;
    }

    #endregion
}
