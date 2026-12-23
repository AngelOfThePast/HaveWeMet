using System;

namespace HaveWeMet;

public static class TimesSeen
{
    #region Answers

    public static bool HasMet(Player player)
    {
        return player.SeenCount + player.OverworldSeenCount > 0;
    }

    public static int Meetings(Player player)
    {
        return player.SeenCount == 0 ? 0 : Math.Max(player.SeenCount - RunGroups.RepeatsWith(player.Id), 1);
    }

    #endregion
}
