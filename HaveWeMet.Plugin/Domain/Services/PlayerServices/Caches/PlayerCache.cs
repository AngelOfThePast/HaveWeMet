using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace HaveWeMet;

public class PlayerCache : IBasicPlayerCache
{
    #region Fields

    private readonly ReaderWriterLockSlim CacheLock = new();
    private Dictionary<int, Player> PlayersDict = null!;
    private SortedSet<Player> PlayersSortedSet = null!;

    #endregion

    #region Methods

    public void Initialize(IComparer<Player> comparer)
    {
        this.CacheLock.EnterWriteLock();
        try
        {
            this.PlayersDict = new Dictionary<int, Player>();
            this.PlayersSortedSet = new SortedSet<Player>(comparer);
        }
        finally
        {
            this.CacheLock.ExitWriteLock();
        }
    }

    public void Add(Player playerToAdd)
    {
        this.CacheLock.EnterWriteLock();
        try
        {
            this.PlayersDict.TryAdd(playerToAdd.Id, playerToAdd);
            this.PlayersSortedSet.Add(playerToAdd);
        }
        finally
        {
            this.CacheLock.ExitWriteLock();
        }
    }

    public void Remove(Player playerToRemove)
    {
        this.CacheLock.EnterWriteLock();
        try
        {
            this.PlayersDict.Remove(playerToRemove.Id, out _);
            this.PlayersSortedSet.RemovePlayer(playerToRemove);
        }
        finally
        {
            this.CacheLock.ExitWriteLock();
        }
    }

    public void Resort(IComparer<Player> comparer)
    {
        this.CacheLock.EnterWriteLock();
        try
        {
            this.PlayersSortedSet = new SortedSet<Player>(this.PlayersSortedSet, comparer);
        }
        finally
        {
            this.CacheLock.ExitWriteLock();
        }
    }

    public Player? Get(int playerId)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.PlayersDict.TryGetValue(playerId, out var player) ? player : null;
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public Player? FindFirst(Func<Player, bool> filter)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.PlayersSortedSet.FirstOrDefault(filter);
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public List<Player> Get(Func<Player, bool> filter)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.PlayersSortedSet.Where(filter).ToList();
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public List<Player> GetAll()
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.PlayersSortedSet.ToList();
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public int Count()
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.PlayersSortedSet.Count;
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public int Count(Func<Player, bool> filter)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.PlayersSortedSet.Count(filter);
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public List<Player> Get(int start, int count)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.PlayersSortedSet.Skip(start).Take(count).ToList();
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public List<Player> Get(Func<Player, bool> filter, int start, int count)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.PlayersSortedSet.Where(filter).Skip(start).Take(count).ToList();
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    #endregion
}
