using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace HaveWeMet;

public class PlayerCategoryCache: IGroupedPlayerCache
{
    #region Fields

    private readonly ReaderWriterLockSlim CacheLock = new();
    private Dictionary<int, Dictionary<int, Player>> CategoryPlayersDict = null!;
    private Dictionary<int, SortedSet<Player>> CategoryPlayersSortedSet = null!;

    #endregion

    #region Methods

    public void Initialize(IComparer<Player> comparer)
    {
        this.CacheLock.EnterWriteLock();
        try
        {
            this.CategoryPlayersDict = new Dictionary<int, Dictionary<int, Player>>();
            this.CategoryPlayersSortedSet = new Dictionary<int, SortedSet<Player>>();

            var categories = ServiceContext.CategoryService.GetCategories();
            this.CategoryPlayersDict.TryAdd(0, new Dictionary<int, Player>());
            this.CategoryPlayersSortedSet.TryAdd(0, new SortedSet<Player>(comparer));
            foreach (var category in categories)
            {
                this.CategoryPlayersDict.TryAdd(category.Id, new Dictionary<int, Player>());
                this.CategoryPlayersSortedSet.TryAdd(category.Id, new SortedSet<Player>(comparer));
            }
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
            if (playerToAdd.AssignedCategories.Count == 0)
            {
                this.CategoryPlayersDict[0].TryAdd(playerToAdd.Id, playerToAdd);
                this.CategoryPlayersSortedSet[0].Add(playerToAdd);
            }
            else
            {
                foreach (var category in playerToAdd.AssignedCategories)
                {
                    this.CategoryPlayersDict[category.Id].TryAdd(playerToAdd.Id, playerToAdd);
                    this.CategoryPlayersSortedSet[category.Id].Add(playerToAdd);
                }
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
            foreach (var category in this.CategoryPlayersDict)
            {
                if (category.Value.ContainsKey(playerToRemove.Id))
                {
                    if (this.CategoryPlayersDict[category.Key].Remove(playerToRemove.Id, out _))
                    {
                        this.CategoryPlayersSortedSet[category.Key].RemovePlayer(playerToRemove);
                    }
                }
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
            foreach (var id in this.CategoryPlayersSortedSet.Keys)
            {
                this.CategoryPlayersSortedSet[id] = new SortedSet<Player>(this.CategoryPlayersSortedSet[id], comparer);
            }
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
            return this.CategoryPlayersDict.Values.SelectMany(d => d.Values).FirstOrDefault(p => p.Id == playerId);
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public Dictionary<int, Player>? GetGroup(int categoryId)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            this.CategoryPlayersDict.TryGetValue(categoryId, out var playerCache);
            return playerCache;
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public void AddGroup(int groupId)
    {
        this.CacheLock.EnterWriteLock();
        try
        {
            this.CategoryPlayersDict.TryAdd(groupId, new Dictionary<int, Player>());
            this.CategoryPlayersSortedSet.TryAdd(groupId, []);
        }
        finally
        {
            this.CacheLock.ExitWriteLock();
        }
    }

    public Player? FindFirst(int groupId, Func<Player, bool> filter)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.CategoryPlayersSortedSet.TryGetValue(groupId, out var playerCache) ? playerCache.FirstOrDefault(filter) : null;
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public List<Player> GetAll(int groupId)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.CategoryPlayersSortedSet.TryGetValue(groupId, out var playerCache) ? playerCache.ToList() : new List<Player>();
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public List<Player> Get(int groupId, int start, int count)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.CategoryPlayersSortedSet.TryGetValue(groupId, out var playerCache) ? playerCache.Skip(start).Take(count).ToList() : new List<Player>();
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public void RemoveGroup(int groupId)
    {
        this.CacheLock.EnterWriteLock();
        try
        {
            this.CategoryPlayersDict.Remove(groupId);
            this.CategoryPlayersSortedSet.Remove(groupId);
        }
        finally
        {
            this.CacheLock.ExitWriteLock();
        }
    }

    public int Count(int groupId)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.CategoryPlayersSortedSet.TryGetValue(groupId, out var playerCache) ? playerCache.Count : 0;
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public int Count(int groupId, Func<Player, bool> filter)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.CategoryPlayersSortedSet.TryGetValue(groupId, out var playerCache) ? playerCache.Count(filter) : 0;
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public List<Player> Get(int categoryId, Func<Player, bool> filter, int start, int count)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.CategoryPlayersSortedSet.TryGetValue(categoryId, out var playerCache) ? playerCache.Where(filter).Skip(start).Take(count).ToList() : new List<Player>();
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    #endregion
}
