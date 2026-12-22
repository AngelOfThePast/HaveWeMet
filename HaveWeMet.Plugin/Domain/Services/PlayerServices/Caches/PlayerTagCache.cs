using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace HaveWeMet;

public class PlayerTagCache : IGroupedPlayerCache
{
    #region Fields

    private readonly ReaderWriterLockSlim CacheLock = new();
    private Dictionary<int, Dictionary<int, Player>> PlayersByTag = null!;
    private Dictionary<int, SortedSet<Player>> SortedPlayersByTag = null!;

    #endregion

    #region Methods

    public void Initialize(IComparer<Player> comparer)
    {
        this.CacheLock.EnterWriteLock();
        try
        {
            this.PlayersByTag = new Dictionary<int, Dictionary<int, Player>>();
            this.SortedPlayersByTag = new Dictionary<int, SortedSet<Player>>();

            this.PlayersByTag.TryAdd(0, new Dictionary<int, Player>());
            this.SortedPlayersByTag.TryAdd(0, new SortedSet<Player>(comparer));
            foreach (var tag in ServiceContext.TagService.GetAllTags())
            {
                this.PlayersByTag.TryAdd(tag.Id, new Dictionary<int, Player>());
                this.SortedPlayersByTag.TryAdd(tag.Id, new SortedSet<Player>(comparer));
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
                this.PlayersByTag[0].TryAdd(player_to_add.Id, player_to_add);
                this.SortedPlayersByTag[0].Add(player_to_add);
            }
            else
            {
                foreach (var assignedTag in player_to_add.AssignedTags)
                {
                    this.PlayersByTag[assignedTag.Id].TryAdd(player_to_add.Id, player_to_add);
                    this.SortedPlayersByTag[assignedTag.Id].Add(player_to_add);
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
            foreach (var tag in this.PlayersByTag)
            {
                if (tag.Value.ContainsKey(player_to_remove.Id))
                {
                    if (this.PlayersByTag[tag.Key].Remove(player_to_remove.Id, out _))
                    {
                        this.SortedPlayersByTag[tag.Key].RemovePlayer(player_to_remove);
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
            foreach (var tagId in this.SortedPlayersByTag.Keys)
            {
                this.SortedPlayersByTag[tagId] = new SortedSet<Player>(this.SortedPlayersByTag[tagId], comparer);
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
            return this.PlayersByTag.SelectMany(x => x.Value)
                                    .FirstOrDefault(x => x.Key == player_id)
                                    .Value;
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public Player? FindFirst(int tag_id, Func<Player, bool> filter)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.SortedPlayersByTag.TryGetValue(tag_id, out var taggedPlayers) ? taggedPlayers.FirstOrDefault(filter) : null;
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public List<Player> Get(int tag_id, Func<Player, bool> filter, int start, int count)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.SortedPlayersByTag.TryGetValue(tag_id, out var taggedPlayers) ? taggedPlayers.Where(filter)
                                                                                                     .Skip(start)
                                                                                                     .Take(count)
                                                                                                     .ToList() : new List<Player>();
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public List<Player> GetAll(int tag_id)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.SortedPlayersByTag.TryGetValue(tag_id, out var taggedPlayers) ? taggedPlayers.ToList() : new List<Player>();
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public Dictionary<int, Player>? GetGroup(int tag_id)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            this.PlayersByTag.TryGetValue(tag_id, out var taggedPlayers);
            return taggedPlayers;
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public void AddGroup(int tag_id)
    {
        this.CacheLock.EnterWriteLock();
        try
        {
            this.PlayersByTag.TryAdd(tag_id, new Dictionary<int, Player>());
            this.SortedPlayersByTag.TryAdd(tag_id, []);
        }
        finally
        {
            this.CacheLock.ExitWriteLock();
        }
    }

    public List<Player> Get(int tag_id, int start, int count)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.SortedPlayersByTag.TryGetValue(tag_id, out var taggedPlayers) ? taggedPlayers.Skip(start)
                                                                                                     .Take(count)
                                                                                                     .ToList() : new List<Player>();
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public void RemoveGroup(int tag_id)
    {
        this.CacheLock.EnterWriteLock();
        try
        {
            this.PlayersByTag.Remove(tag_id);
            this.SortedPlayersByTag.Remove(tag_id);
        }
        finally
        {
            this.CacheLock.ExitWriteLock();
        }
    }

    public int Count(int tag_id)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.SortedPlayersByTag.TryGetValue(tag_id, out var taggedPlayers) ? taggedPlayers.Count : 0;
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public int Count(int tag_id, Func<Player, bool> filter)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.SortedPlayersByTag.TryGetValue(tag_id, out var taggedPlayers) ? taggedPlayers.Count(filter) : 0;
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    #endregion
}
