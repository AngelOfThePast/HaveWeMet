using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public class PlayerCache
{
    #region Properties

    private Dictionary<int, Player> PlayersById { get; } = [];
    private List<Player> SortedPlayers { get; set; } = [];
    private IComparer<Player> Comparer { get; set; }

    #endregion

    #region Constructors

    public PlayerCache(IComparer<Player> comparer)
    {
        this.Comparer = comparer;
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
        this.Remove(player_to_add);
        this.PlayersById[player_to_add.Id] = player_to_add;
        var foundIndex = this.SortedPlayers.BinarySearch(player_to_add, this.Comparer);
        this.SortedPlayers.Insert(foundIndex < 0 ? ~foundIndex : foundIndex, player_to_add);
    }

    #endregion

    #region Update

    public void Resort(IComparer<Player> comparer)
    {
        this.Comparer = comparer;
        this.SortedPlayers = this.SortedPlayers.Order(comparer)
                                               .ToList();
    }

    #endregion

    #region Delete

    public void Remove(Player player_to_remove)
    {
        // A name, a last seen or a times seen can change while the player is in the list, so only their ID still finds them.
        if (this.PlayersById.Remove(player_to_remove.Id))
        {
            this.SortedPlayers.RemoveAll(p => p.Id == player_to_remove.Id);
        }
    }

    #endregion
}
