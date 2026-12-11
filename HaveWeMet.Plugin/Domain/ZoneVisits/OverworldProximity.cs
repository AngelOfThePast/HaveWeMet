using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using HaveWeMet.Data;

namespace HaveWeMet.Domain;

public static class OverworldProximity
{
    public static readonly string[] Labels = ["10y", "20y", "30y", "40y", "50y", "Unbounded"];
    private static readonly float?[] Yalms = [10f, 20f, 30f, 40f, 50f, null];

    public static List<PlayerData> Near(List<PlayerData> players, VisitFrame? visit)
    {
        if (visit == null || RangeOf(ServiceContext.ConfigService.GetConfig().OverworldProximity) is not { } range)
            return players;

        var you = new Vector2(visit.YourPosition.X, visit.YourPosition.Z);
        return players.Where(player => !player.IsOutOfSight && Vector2.Distance(new Vector2(player.Position.X, player.Position.Z), you) <= range).ToList();
    }

    private static float? RangeOf(int index) => index >= 0 && index < Yalms.Length ? Yalms[index] : null;
}
