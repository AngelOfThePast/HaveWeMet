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

    public void Add(Player player_to_add)
    {
        this.CacheLock.EnterWriteLock();
        try
        {
            this.PlayersDict.TryAdd(player_to_add.Id, player_to_add);
            this.PlayersSortedSet.Add(player_to_add);
        }
        finally
        {
            this.CacheLock.ExitWriteLock();
        }
    }

    public void Remove(Player player_to_remove)
    {
        this.CacheLock.EnterWriteLock();
        try
        {
            this.PlayersDict.Remove(player_to_remove.Id, out _);
            this.PlayersSortedSet.RemovePlayer(player_to_remove);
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

    public Player? Get(int player_id)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.PlayersDict.TryGetValue(player_id, out var cachedPlayer) ? cachedPlayer : null;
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
            return this.PlayersSortedSet.Where(filter)
                                        .ToList();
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
            return this.PlayersSortedSet.Skip(start)
                                        .Take(count)
                                        .ToList();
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
            return this.PlayersSortedSet.Where(filter)
                                        .Skip(start)
                                        .Take(count)
                                        .ToList();
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    #endregion
}
