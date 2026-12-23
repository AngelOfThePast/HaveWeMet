using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public class PlayerCache
{
    #region Properties

    private Dictionary<int, Player> PlayersById { get; } = [];
    private SortedSet<Player> SortedPlayers { get; set; }

    #endregion

    #region Constructors

    public PlayerCache(IComparer<Player> comparer)
    {
        this.SortedPlayers = new SortedSet<Player>(comparer);
    }

    #endregion

    #region Get

    public Player? Get(int player_id) => this.PlayersById.GetValueOrDefault(player_id);

    public Player? FindFirst(Func<Player, bool> filter) => this.SortedPlayers.FirstOrDefault(filter);

    public List<Player> GetAll() => this.SortedPlayers.ToList();

    public List<Player> Get(Func<Player, bool> filter)
    {
        return this.SortedPlayers.Where(filter)
                                 .ToList();
    }

    public List<Player> Get(Func<Player, bool> filter, int start, int count)
    {
        return this.SortedPlayers.Where(filter)
                                 .Skip(start)
                                 .Take(count)
                                 .ToList();
    }

    public int Count() => this.SortedPlayers.Count;

    public int Count(Func<Player, bool> filter) => this.SortedPlayers.Count(filter);

    #endregion

    #region Add

    public void Add(Player player_to_add)
    {
        this.PlayersById.TryAdd(player_to_add.Id, player_to_add);
        this.SortedPlayers.Add(player_to_add);
    }

    #endregion

    #region Update

    public void Resort(IComparer<Player> comparer) => this.SortedPlayers = new SortedSet<Player>(this.SortedPlayers, comparer);

    #endregion

    #region Delete

    public void Remove(Player player_to_remove)
    {
        if (this.PlayersById.Remove(player_to_remove.Id) && !this.SortedPlayers.Remove(player_to_remove))
        {
            this.SortedPlayers.RemoveWhere(p => p.Id == player_to_remove.Id);
        }
    }

    #endregion
}
