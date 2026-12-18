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

    public void Add(Player playerToAdd)
    {
        this.CacheLock.EnterWriteLock();
        try
        {
            if (playerToAdd.AssignedTags.Count == 0)
            {
                this.TagPlayersDict[0].TryAdd(playerToAdd.Id, playerToAdd);
                this.TagPlayersSortedSet[0].Add(playerToAdd);
            }
            else
            {
                foreach (var tag in playerToAdd.AssignedTags)
                {
                    this.TagPlayersDict[tag.Id].TryAdd(playerToAdd.Id, playerToAdd);
                    this.TagPlayersSortedSet[tag.Id].Add(playerToAdd);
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
            foreach (var tag in this.TagPlayersDict)
            {
                if (tag.Value.ContainsKey(playerToRemove.Id))
                {
                    if (this.TagPlayersDict[tag.Key].Remove(playerToRemove.Id, out _))
                    {
                        this.TagPlayersSortedSet[tag.Key].RemovePlayer(playerToRemove);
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

    public Player? Get(int playerId)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.TagPlayersDict.SelectMany(x => x.Value).FirstOrDefault(x => x.Key == playerId).Value;
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public Player? FindFirst(int groupId, Func<Player, bool> filter)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.TagPlayersSortedSet.TryGetValue(groupId, out var sortedSet) ? sortedSet.FirstOrDefault(filter) : null;
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public List<Player> Get(int groupId, Func<Player, bool> filter, int start, int count)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.TagPlayersSortedSet.TryGetValue(groupId, out var sortedSet) ? sortedSet.Where(filter).Skip(start).Take(count).ToList() : new List<Player>();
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
            return this.TagPlayersSortedSet.TryGetValue(groupId, out var sortedSet) ? sortedSet.ToList() : new List<Player>();
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    public Dictionary<int, Player>? GetGroup(int groupId)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            this.TagPlayersDict.TryGetValue(groupId, out var dict);
            return dict;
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
            this.TagPlayersDict.TryAdd(groupId, new Dictionary<int, Player>());
            this.TagPlayersSortedSet.TryAdd(groupId, []);
        }
        finally
        {
            this.CacheLock.ExitWriteLock();
        }
    }

    public List<Player> Get(int groupId, int start, int count)
    {
        this.CacheLock.EnterReadLock();
        try
        {
            return this.TagPlayersSortedSet.TryGetValue(groupId, out var sortedSet) ? sortedSet.Skip(start).Take(count).ToList() : new List<Player>();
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
            this.TagPlayersDict.Remove(groupId);
            this.TagPlayersSortedSet.Remove(groupId);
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
            return this.TagPlayersSortedSet.TryGetValue(groupId, out var sortedSet) ? sortedSet.Count : 0;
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
            return this.TagPlayersSortedSet.TryGetValue(groupId, out var sortedSet) ? sortedSet.Count(filter) : 0;
        }
        finally
        {
            this.CacheLock.ExitReadLock();
        }
    }

    #endregion
}
