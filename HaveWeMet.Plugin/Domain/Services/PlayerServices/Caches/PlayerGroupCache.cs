using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace HaveWeMet;

public class PlayerGroupCache: IGroupedPlayerCache
{
    #region Fields

    private readonly ReaderWriterLockSlim CacheLock = new();
    private Dictionary<int, Dictionary<int, Player>> PlayersByGroup = null!;
    private Dictionary<int, SortedSet<Player>> SortedPlayersByGroup = null!;

    #endregion

    #region Methods

    public void Initialize(IComparer<Player> comparer)
    {
        this.CacheLock.EnterWriteLock();
        try
        {
            this.PlayersByGroup = new Dictionary<int, Dictionary<int, Player>>();
            this.SortedPlayersByGroup = new Dictionary<int, SortedSet<Player>>();

            this.PlayersByGroup.TryAdd(0, new Dictionary<int, Player>());
            this.SortedPlayersByGroup.TryAdd(0, new SortedSet<Player>(comparer));
            foreach (var savedGroup in ServiceContext.GroupService.GetGroups())
            {
                this.PlayersByGroup.TryAdd(savedGroup.Id, new Dictionary<int, Player>());
                this.SortedPlayersByGroup.TryAdd(savedGroup.Id, new SortedSet<Player>(comparer));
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
            if (player_to_add.AssignedGroups.Count == 0)
            {
                this.PlayersByGroup[0].TryAdd(player_to_add.Id, player_to_add);
                this.SortedPlayersByGroup[0].Add(player_to_add);
            }
            else
            {
                foreach (var assignedGroup in player_to_add.AssignedGroups)
                {
                    this.PlayersByGroup[assignedGroup.Id].TryAdd(player_to_add.Id, player_to_add);
                    this.SortedPlayersByGroup[assignedGroup.Id].Add(player_to_add);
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
            foreach (var groupPlayers in this.PlayersByGroup)
            {
                if (groupPlayers.Value.ContainsKey(player_to_remove.Id))
                {
                    if (this.PlayersByGroup[groupPlayers.Key].Remove(player_to_remove.Id, out _))
                    {
                        this.SortedPlayersByGroup[groupPlayers.Key].RemovePlayer(player_to_remove);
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
            foreach (var groupId in this.SortedPlayersByGroup.Keys)
            {
                this.SortedPlayersByGroup[groupId] = new SortedSet<Player>(this.SortedPlayersByGroup[groupId], comparer);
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
            return this.PlayersByGroup.Values.SelectMany(d => d.Values)
                                             .FirstOrDefault(p => p.Id == player_id);
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public Dictionary<int, Player>? GetGroup(int group_id)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            this.PlayersByGroup.TryGetValue(group_id, out var playerCache);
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
            this.PlayersByGroup.TryAdd(group_id, new Dictionary<int, Player>());
            this.SortedPlayersByGroup.TryAdd(group_id, []);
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
            return this.SortedPlayersByGroup.TryGetValue(group_id, out var playerCache) ? playerCache.FirstOrDefault(filter) : null;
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
            return this.SortedPlayersByGroup.TryGetValue(group_id, out var playerCache) ? playerCache.ToList() : new List<Player>();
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
            return this.SortedPlayersByGroup.TryGetValue(group_id, out var playerCache) ? playerCache.Skip(start)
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
            this.PlayersByGroup.Remove(group_id);
            this.SortedPlayersByGroup.Remove(group_id);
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
            return this.SortedPlayersByGroup.TryGetValue(group_id, out var playerCache) ? playerCache.Count : 0;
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
            return this.SortedPlayersByGroup.TryGetValue(group_id, out var playerCache) ? playerCache.Count(filter) : 0;
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public List<Player> Get(int group_id, Func<Player, bool> filter, int start, int count)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.SortedPlayersByGroup.TryGetValue(group_id, out var playerCache) ? playerCache.Where(filter)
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
