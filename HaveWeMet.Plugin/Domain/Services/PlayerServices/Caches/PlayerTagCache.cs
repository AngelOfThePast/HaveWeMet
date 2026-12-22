using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace HaveWeMet;

public class PlayerTagCache : IGroupedPlayerCache
{
    #region Fields

    private readonly ReaderWriterLockSlim CacheLock = new();
    private Dictionary<int, Dictionary<int, Player>> TagPlayersDict = null!;
    private Dictionary<int, SortedSet<Player>> TagPlayersSortedSet = null!;

    #endregion

    #region Methods

    public void Initialize(IComparer<Player> comparer)
    {
        this.CacheLock.EnterWriteLock();
        try
        {
            this.TagPlayersDict = new Dictionary<int, Dictionary<int, Player>>();
            this.TagPlayersSortedSet = new Dictionary<int, SortedSet<Player>>();

            var tags = ServiceContext.TagService.GetAllTags();
            this.TagPlayersDict.TryAdd(0, new Dictionary<int, Player>());
            this.TagPlayersSortedSet.TryAdd(0, new SortedSet<Player>(comparer));
            foreach (var tag in tags)
            {
                this.TagPlayersDict.TryAdd(tag.Id, new Dictionary<int, Player>());
                this.TagPlayersSortedSet.TryAdd(tag.Id, new SortedSet<Player>(comparer));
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
            if (player_to_add.AssignedTags.Count == 0)
            {
                this.TagPlayersDict[0].TryAdd(player_to_add.Id, player_to_add);
                this.TagPlayersSortedSet[0].Add(player_to_add);
            }
            else
            {
                foreach (var assignedTag in player_to_add.AssignedTags)
                {
                    this.TagPlayersDict[assignedTag.Id].TryAdd(player_to_add.Id, player_to_add);
                    this.TagPlayersSortedSet[assignedTag.Id].Add(player_to_add);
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
            foreach (var tag in this.TagPlayersDict)
            {
                if (tag.Value.ContainsKey(player_to_remove.Id))
                {
                    if (this.TagPlayersDict[tag.Key].Remove(player_to_remove.Id, out _))
                    {
                        this.TagPlayersSortedSet[tag.Key].RemovePlayer(player_to_remove);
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
            foreach (var tagId in this.TagPlayersSortedSet.Keys)
            {
                this.TagPlayersSortedSet[tagId] = new SortedSet<Player>(this.TagPlayersSortedSet[tagId], comparer);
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
            return this.TagPlayersDict.SelectMany(x => x.Value)
                                      .FirstOrDefault(x => x.Key == player_id)
                                      .Value;
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public Player? FindFirst(int group_id, Func<Player, bool> filter)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.TagPlayersSortedSet.TryGetValue(group_id, out var taggedPlayers) ? taggedPlayers.FirstOrDefault(filter) : null;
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
            return this.TagPlayersSortedSet.TryGetValue(group_id, out var taggedPlayers) ? taggedPlayers.Where(filter)
                                                                                                        .Skip(start)
                                                                                                        .Take(count)
                                                                                                        .ToList() : new List<Player>();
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
            return this.TagPlayersSortedSet.TryGetValue(group_id, out var taggedPlayers) ? taggedPlayers.ToList() : new List<Player>();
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
            this.TagPlayersDict.TryGetValue(group_id, out var dict);
            return dict;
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
            this.TagPlayersDict.TryAdd(group_id, new Dictionary<int, Player>());
            this.TagPlayersSortedSet.TryAdd(group_id, []);
        }
        finally
        {
            this.CacheLock.ExitWriteLock();
        }
    }

    public List<Player> Get(int group_id, int start, int count)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.TagPlayersSortedSet.TryGetValue(group_id, out var taggedPlayers) ? taggedPlayers.Skip(start)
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
            this.TagPlayersDict.Remove(group_id);
            this.TagPlayersSortedSet.Remove(group_id);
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
            return this.TagPlayersSortedSet.TryGetValue(group_id, out var taggedPlayers) ? taggedPlayers.Count : 0;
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
            return this.TagPlayersSortedSet.TryGetValue(group_id, out var taggedPlayers) ? taggedPlayers.Count(filter) : 0;
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    #endregion
}
