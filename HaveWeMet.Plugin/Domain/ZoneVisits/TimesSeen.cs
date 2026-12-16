using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public static class TimesSeen
{
    public static bool HasMet(Player player) => player.SeenCount + player.OverworldSeenCount > 0;
}
