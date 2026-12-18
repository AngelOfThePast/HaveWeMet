using System;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public static class TimesSeen
{
    #region Methods

    public static bool HasMet(Player player) => player.SeenCount + player.OverworldSeenCount > 0;

    public static int Meetings(Player player) =>
        player.SeenCount == 0 ? 0 : Math.Max(player.SeenCount - FarmParties.RepeatsWith(player.Id), 1);

    #endregion
}
