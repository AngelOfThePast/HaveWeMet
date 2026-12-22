using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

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
        var admitted = players.Where(p => (circle?.Includes(p) == true) ||
                                          (savesKnownPlayers &&
                                           (ServiceContext.PlayerDataService.GetPlayer(p.ContentId, p.Name, p.HomeWorld) != null)))
                              .ToList();
        return OverworldProximity.Near(admitted, visit);
    }

    #endregion
}
