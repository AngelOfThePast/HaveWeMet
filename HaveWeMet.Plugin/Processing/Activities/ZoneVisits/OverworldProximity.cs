using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace HaveWeMet;

public static class OverworldProximity
{
    #region Properties

    private static float[] Yalms { get; } = [5f, 10f, 20f];
    public static string[] Labels => Yalms.Select(y => string.Format(Language.YalmsShort, y)).ToArray();

    #endregion

    #region Answers

    public static List<PlayerData> Near(List<PlayerData> players, VisitFrame? visit)
    {
        if (visit == null)
        {
            return players;
        }

        var range = Yalms[Math.Clamp(ServiceContext.ConfigService.GetConfig().OverworldProximity, 0, Yalms.Length - 1)];
        var you = new Vector2(visit.YourPosition.X, visit.YourPosition.Z);
        return players.Where(p => !p.IsOutOfSight && Vector2.Distance(new Vector2(p.Position.X, p.Position.Z), you) <= range)
                      .ToList();
    }

    #endregion
}
