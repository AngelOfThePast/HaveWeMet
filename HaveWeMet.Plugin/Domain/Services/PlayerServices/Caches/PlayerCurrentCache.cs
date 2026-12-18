using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace HaveWeMet;

public class PlayerCurrentCache: IBasicPlayerCache
{
    #region Fields

    private readonly ReaderWriterLockSlim CacheLock = new();
    private Dictionary<int, Player> CurrentDict = new();
    private SortedSet<Player> CurrentSortedSet = [];
    private HashSet<int> CurrentPlayerIds = [];

    #endregion

    #region Methods

    public void Initialize(IComparer<Player> comparer)
    {
        this.CacheLock.EnterWriteLock();
        try
        {
            this.CurrentDict = new Dictionary<int, Player>();
            this.CurrentSortedSet = new SortedSet<Player>(comparer);
            this.CurrentPlayerIds = [];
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
            if (this.CurrentPlayerIds.Contains(playerToAdd.Id) || playerToAdd.IsCurrent)
            {
                playerToAdd.IsCurrent = true;
                this.CurrentDict.TryAdd(playerToAdd.Id, playerToAdd);
                this.CurrentSortedSet.Add(playerToAdd);
            }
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
            if (this.CurrentDict.Remove(playerToRemove.Id, out _))
            {
                this.CurrentSortedSet.RemovePlayer(playerToRemove);
            }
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
            this.CurrentSortedSet = new SortedSet<Player>(this.CurrentSortedSet, comparer);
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
            return this.CurrentDict.GetValueOrDefault(playerId);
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
            return this.CurrentSortedSet.FirstOrDefault(filter);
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
            return this.CurrentSortedSet.Where(filter).Skip(start).Take(count).ToList();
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
            return this.CurrentSortedSet.Where(filter).ToList();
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
            return this.CurrentSortedSet.ToList();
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
            return this.CurrentSortedSet.Count;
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
            return this.CurrentSortedSet.Count(filter);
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
            return this.CurrentSortedSet.Skip(start).Take(count).ToList();
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public void ClearIds()
    {
        this.CacheLock.EnterWriteLock();
        try
        {
            this.CurrentPlayerIds = new HashSet<int>();
        }
        finally
        {
            this.CacheLock.ExitWriteLock();
        }
    }

    public void SaveIds()
    {
        this.CacheLock.EnterWriteLock();
        try
        {
            if (this.CurrentDict.Count != 0)
            {
                foreach (var player in this.CurrentDict.Keys)
                {
                    this.CurrentPlayerIds.Add(player);
                }
            }
        }
        finally
        {
            this.CacheLock.ExitWriteLock();
        }
    }

    public void SetIds(IEnumerable<int> ids)
    {
        this.CacheLock.EnterWriteLock();
        try
        {
            this.CurrentPlayerIds = [..ids];
        }
        finally
        {
            this.CacheLock.ExitWriteLock();
        }
    }

    public int[] GetIds()
    {
        this.CacheLock.EnterReadLock();
        try
        {
            var ids = new HashSet<int>();
            if (this.CurrentDict.Count != 0)
            {
                foreach (var player in this.CurrentDict.Keys)
                {
                    ids.Add(player);
                }
            }

            return ids.ToArray();
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    #endregion
}
