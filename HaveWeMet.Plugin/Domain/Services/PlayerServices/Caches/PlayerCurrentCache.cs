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

    public void Add(Player player_to_add)
    {
        this.CacheLock.EnterWriteLock();
        try
        {
            if (this.CurrentPlayerIds.Contains(player_to_add.Id) ||
                player_to_add.IsCurrent)
            {
                player_to_add.IsCurrent = true;
                this.CurrentDict.TryAdd(player_to_add.Id, player_to_add);
                this.CurrentSortedSet.Add(player_to_add);
            }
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
            if (this.CurrentDict.Remove(player_to_remove.Id, out _))
            {
                this.CurrentSortedSet.RemovePlayer(player_to_remove);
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

    public Player? Get(int player_id)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.CurrentDict.GetValueOrDefault(player_id);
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
            return this.CurrentSortedSet.Where(filter)
                                        .Skip(start)
                                        .Take(count)
                                        .ToList();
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
            return this.CurrentSortedSet.Where(filter)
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
            return this.CurrentSortedSet.Skip(start)
                                        .Take(count)
                                        .ToList();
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
