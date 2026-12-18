using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Data;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public static class OverworldAdmission
{
    #region Properties

    private static bool IsLeavingZone => ServiceContext.EncounterService.GetCurrentEncounter()?.IsZoneVisit == true;

    #endregion

    #region Methods

    public static List<PlayerData> Admit(List<PlayerData> players, VisitFrame? visit, SocialCircle? circle)
    {
        if (visit == null)
        {
            return IsLeavingZone ? [] : players;
        }

        var config = ServiceContext.ConfigService.GetConfig();
        if (!config.TrackPassersby)
        {
            return [];
        }

        var savesKnownPlayers = config.OverworldEncounters == OverworldEncounters.KnownPlayers;
        var admitted = players.Where(player => IsInCircle(player, circle) || (savesKnownPlayers && IsKnown(player))).ToList();
        return OverworldProximity.Near(admitted, visit);
    }

    private static bool IsInCircle(PlayerData player, SocialCircle? circle) => circle?.Includes(player) == true;

    private static bool IsKnown(PlayerData player) =>
        ServiceContext.PlayerDataService.GetPlayer(player.ContentId, player.Name, player.HomeWorld) != null;

    #endregion
}
