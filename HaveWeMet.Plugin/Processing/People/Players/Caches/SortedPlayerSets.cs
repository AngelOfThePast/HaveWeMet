using System.Collections.Generic;

namespace HaveWeMet;

public static class SortedPlayerSets
{
    #region Methods

    public static void RemovePlayer(this SortedSet<Player> players, Player player_to_remove)
    {
        if (!players.Remove(player_to_remove))
        {
            players.RemoveWhere(candidate => candidate.Id == player_to_remove.Id);
        }
    }

    #endregion
}
