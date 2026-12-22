using System;

namespace HaveWeMet;

public static class TimesSeen
{
    #region Methods

    public static bool HasMet(Player player)
    {
        return player.SeenCount + player.OverworldSeenCount > 0;
    }

    public static int Meetings(Player player)
    {
        return player.SeenCount == 0 ? 0 : Math.Max(player.SeenCount - FarmParties.RepeatsWith(player.Id), 1);
    }

    #endregion
}
