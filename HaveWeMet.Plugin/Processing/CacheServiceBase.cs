using System.Collections.Concurrent;

namespace HaveWeMet;

public abstract class CacheServiceBase<T>
{
    #region Properties

    protected ConcurrentDictionary<int, T> Cache { get; set; } = [];

    #endregion
}
