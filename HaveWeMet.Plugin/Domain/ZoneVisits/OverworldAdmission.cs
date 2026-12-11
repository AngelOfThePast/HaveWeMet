using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Data;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public static class OverworldAdmission
{
    public static List<PlayerData> Admit(List<PlayerData> players, VisitFrame? visit, SocialCircle? circle)
    {
        if (visit == null)
            return players;

        var config = ServiceContext.ConfigService.GetConfig();
        if (!config.TrackPassersby)
            return [];

        var mode = config.OverworldEncounters;
        var admitted = mode switch
        {
            OverworldEncounters.All => players,
            OverworldEncounters.KnownPlayers => players.Where(player => IsInCircle(player, circle) || IsKnown(player)).ToList(),
            OverworldEncounters.SocialLists => players.Where(player => IsInCircle(player, circle)).ToList(),
            _ => [],
        };
        return OverworldProximity.Near(admitted, visit);
    }

    private static bool IsInCircle(PlayerData player, SocialCircle? circle) => circle?.Includes(player) == true;

    private static bool IsKnown(PlayerData player) =>
        ServiceContext.PlayerDataService.GetPlayer(player.ContentId, player.Name, player.HomeWorld) is { } known && TimesSeen.HasMet(known);
}
