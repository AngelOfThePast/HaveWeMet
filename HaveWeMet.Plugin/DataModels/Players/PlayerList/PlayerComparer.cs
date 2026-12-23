using System;
using System.Collections.Generic;

namespace HaveWeMet;

public class PlayerComparer : IComparer<Player>
{
    #region Properties

    private PlayerSortOrder SortOrder { get; }

    #endregion

    #region Constructors

    public PlayerComparer(PlayerSortOrder sort_order)
    {
        this.SortOrder = sort_order;
    }

    #endregion

    #region Answers

    public int Compare(Player? first_player, Player? second_player)
    {
        if (ReferenceEquals(first_player, second_player))
        {
            return 0;
        }

        if (first_player == null || second_player == null)
        {
            return first_player == null ? -1 : 1;
        }

        var order = this.CompareBySortOrder(first_player, second_player);
        order = order == 0 ? string.Compare(first_player.Name, second_player.Name, StringComparison.OrdinalIgnoreCase) : order;
        order = order == 0 ? first_player.WorldId.CompareTo(second_player.WorldId) : order;
        return order == 0 ? first_player.Created.CompareTo(second_player.Created) : order;
    }

    private int CompareBySortOrder(Player first_player, Player second_player)
    {
        return this.SortOrder switch
        {
            PlayerSortOrder.Recent => second_player.LastSeen.CompareTo(first_player.LastSeen),
            PlayerSortOrder.MostSeen => TimesSeen.Meetings(second_player).CompareTo(TimesSeen.Meetings(first_player)),
            _ => 0,
        };
    }

    #endregion

}
