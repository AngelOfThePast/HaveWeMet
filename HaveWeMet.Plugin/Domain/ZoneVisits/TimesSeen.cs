using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public static class TimesSeen
{
    private static OverworldSeenMode Mode => ServiceContext.ConfigService.GetConfig().OverworldSeenMode;

    public static int Of(Player player) =>
        player.SeenCount + (Mode is OverworldSeenMode.Combined or OverworldSeenMode.Both ? player.OverworldSeenCount : 0);

    public static bool HasMet(Player player) => player.SeenCount + player.OverworldSeenCount > 0;

    public static bool ShowsOverworldSeparately => Mode is OverworldSeenMode.Separate or OverworldSeenMode.Both;
}
