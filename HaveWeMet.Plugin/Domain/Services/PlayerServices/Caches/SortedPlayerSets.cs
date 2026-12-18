using System.Collections.Generic;
using HaveWeMet.Models;

namespace HaveWeMet.Domain.Caches;

public static class SortedPlayerSets
{
    #region Methods

    public static void RemovePlayer(this SortedSet<Player> players, Player player)
    {
        if (!players.Remove(player))
        {
            players.RemoveWhere(candidate => candidate.Id == player.Id);
        }
    }

    #endregion
}
