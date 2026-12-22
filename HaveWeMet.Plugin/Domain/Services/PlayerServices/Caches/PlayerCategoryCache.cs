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

    public void Add(Player player_to_add)
    {
        this.CacheLock.EnterWriteLock();
        try
        {
            if (player_to_add.AssignedCategories.Count == 0)
            {
                this.CategoryPlayersDict[0].TryAdd(player_to_add.Id, player_to_add);
                this.CategoryPlayersSortedSet[0].Add(player_to_add);
            }
            else
            {
                foreach (var assignedCategory in player_to_add.AssignedCategories)
                {
                    this.CategoryPlayersDict[assignedCategory.Id].TryAdd(player_to_add.Id, player_to_add);
                    this.CategoryPlayersSortedSet[assignedCategory.Id].Add(player_to_add);
                }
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
            foreach (var category in this.CategoryPlayersDict)
            {
                if (category.Value.ContainsKey(player_to_remove.Id))
                {
                    if (this.CategoryPlayersDict[category.Key].Remove(player_to_remove.Id, out _))
                    {
                        this.CategoryPlayersSortedSet[category.Key].RemovePlayer(player_to_remove);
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
            foreach (var categoryId in this.CategoryPlayersSortedSet.Keys)
            {
                this.CategoryPlayersSortedSet[categoryId] = new SortedSet<Player>(this.CategoryPlayersSortedSet[categoryId], comparer);
            }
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
            return this.CategoryPlayersDict.Values.SelectMany(d => d.Values)
                                                  .FirstOrDefault(p => p.Id == player_id);
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public Dictionary<int, Player>? GetGroup(int category_id)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            this.CategoryPlayersDict.TryGetValue(category_id, out var playerCache);
            return playerCache;
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public void AddGroup(int group_id)
    {
        this.CacheLock.EnterWriteLock();
        try
        {
            this.CategoryPlayersDict.TryAdd(group_id, new Dictionary<int, Player>());
            this.CategoryPlayersSortedSet.TryAdd(group_id, []);
        }
        finally
        {
            this.CacheLock.ExitWriteLock();
        }
    }

    public Player? FindFirst(int group_id, Func<Player, bool> filter)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.CategoryPlayersSortedSet.TryGetValue(group_id, out var playerCache) ? playerCache.FirstOrDefault(filter) : null;
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public List<Player> GetAll(int group_id)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.CategoryPlayersSortedSet.TryGetValue(group_id, out var playerCache) ? playerCache.ToList() : new List<Player>();
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public List<Player> Get(int group_id, int start, int count)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.CategoryPlayersSortedSet.TryGetValue(group_id, out var playerCache) ? playerCache.Skip(start)
                                                                                                         .Take(count)
                                                                                                         .ToList() : new List<Player>();
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public void RemoveGroup(int group_id)
    {
        this.CacheLock.EnterWriteLock();
        try
        {
            this.CategoryPlayersDict.Remove(group_id);
            this.CategoryPlayersSortedSet.Remove(group_id);
        }
        finally
        {
            this.CacheLock.ExitWriteLock();
        }
    }

    public int Count(int group_id)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.CategoryPlayersSortedSet.TryGetValue(group_id, out var playerCache) ? playerCache.Count : 0;
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public int Count(int group_id, Func<Player, bool> filter)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.CategoryPlayersSortedSet.TryGetValue(group_id, out var playerCache) ? playerCache.Count(filter) : 0;
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public List<Player> Get(int category_id, Func<Player, bool> filter, int start, int count)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.CategoryPlayersSortedSet.TryGetValue(category_id, out var playerCache) ? playerCache.Where(filter)
                                                                                                            .Skip(start)
                                                                                                            .Take(count)
                                                                                                            .ToList() : new List<Player>();
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    #endregion
}
