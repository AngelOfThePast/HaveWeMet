using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Data;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public static class OverworldAdmission
{
    public static List<PlayerData> Admit(List<PlayerData> players, VisitFrame? visit, SocialCircle? circle, List<SeenEmote> emotes)
    {
        if (visit == null)
            return IsLeavingZone ? [] : players;

        var config = ServiceContext.ConfigService.GetConfig();
        if (!config.TrackPassersby)
            return [];

        var savesKnownPlayers = config.OverworldEncounters == OverworldEncounters.KnownPlayers;
        var admitted = players.Where(player => IsInCircle(player, circle) || (savesKnownPlayers && IsKnown(player))).ToList();
        var emotedIds = emotes.Select(emote => emote.Player.ContentId).ToHashSet();
        return OverworldProximity.Near(admitted, visit).UnionBy(players.Where(player => emotedIds.Contains(player.ContentId)), player => player.ContentId).ToList();
    }

    private static bool IsLeavingZone => ServiceContext.EncounterService.GetCurrentEncounter()?.IsZoneVisit == true;

    private static bool IsInCircle(PlayerData player, SocialCircle? circle) => circle?.Includes(player) == true;

    private static bool IsKnown(PlayerData player) =>
        ServiceContext.PlayerDataService.GetPlayer(player.ContentId, player.Name, player.HomeWorld) is { } known && TimesSeen.HasMet(known);
}
