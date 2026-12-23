using System;
using System.Collections.Generic;

namespace HaveWeMet;

public class GroupedPlayerCache
{
    #region Properties

    private Dictionary<int, PlayerCache> CachesByGroup { get; } = [];
    private IComparer<Player> Comparer { get; set; }

    #endregion

    #region Constructors

    public GroupedPlayerCache(IComparer<Player> comparer)
    {
        this.Comparer = comparer;
    }

    #endregion

    #region Get

    public List<Player> GetAll(int group_id)
    {
        return this.CachesByGroup.GetValueOrDefault(group_id)?.GetAll() ?? [];
    }

    public List<Player> Get(int group_id, Func<Player, bool> filter, int start, int count)
    {
        return this.CachesByGroup.GetValueOrDefault(group_id)?.Get(filter, start, count) ?? [];
    }

    public int Count(int group_id) => this.CachesByGroup.GetValueOrDefault(group_id)?.Count() ?? 0;

    public int Count(int group_id, Func<Player, bool> filter) => this.CachesByGroup.GetValueOrDefault(group_id)?.Count(filter) ?? 0;

    #endregion

    #region Add

    public void Add(Player player_to_add, IEnumerable<int> group_ids)
    {
        foreach (var groupId in group_ids)
        {
            if (!this.CachesByGroup.TryGetValue(groupId, out var groupCache))
            {
                this.CachesByGroup[groupId] = groupCache = new PlayerCache(this.Comparer);
            }

            groupCache.Add(player_to_add);
        }
    }

    #endregion

    #region Update

    public void Resort(IComparer<Player> comparer)
    {
        this.Comparer = comparer;
        foreach (var groupCache in this.CachesByGroup.Values)
        {
            groupCache.Resort(comparer);
        }
    }

    #endregion

    #region Delete

    public void Remove(Player player_to_remove)
    {
        foreach (var groupCache in this.CachesByGroup.Values)
        {
            groupCache.Remove(player_to_remove);
        }
    }

    public void RemoveGroup(int group_id) => this.CachesByGroup.Remove(group_id);

    #endregion
}
