using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace HaveWeMet;

public static class OverworldProximity
{
    #region Fields

    public static readonly string[] Labels = ["5y", "10y", "20y"];
    private static readonly float[] Yalms = [5f, 10f, 20f];

    #endregion

    #region Methods

    public static List<PlayerData> Near(List<PlayerData> players, VisitFrame? visit)
    {
        if (visit == null)
        {
            return players;
        }

        var range = RangeOf(ServiceContext.ConfigService.GetConfig().OverworldProximity);
        var you = new Vector2(visit.YourPosition.X, visit.YourPosition.Z);
        return players.Where(p => !p.IsOutOfSight &&
                                  Vector2.Distance(new Vector2(p.Position.X, p.Position.Z), you) <= range)
                      .ToList();
    }

    private static float RangeOf(int index)
    {
        return Yalms[Math.Clamp(index, 0, Yalms.Length - 1)];
    }

    #endregion
}
