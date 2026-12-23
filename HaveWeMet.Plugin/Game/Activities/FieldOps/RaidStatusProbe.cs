using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;

namespace HaveWeMet;

public static class RaidStatusProbe
{
    #region Fields

    private const long IntervalMilliseconds = 30000;
    private const string LogFileName = "raid-status-probe.log";

    #endregion

    #region Properties

    private static long LastLogged { get; set; }

    #endregion

    #region Actions

    public static void Log(List<PlayerData> players, uint[] your_status_ids, long now)
    {
        if (now - LastLogged < IntervalMilliseconds)
        {
            return;
        }

        LastLogged = now;
        var counts = players.SelectMany(p => p.StatusIds.Where(s => s != 0)
                                                        .Distinct())
                            .GroupBy(s => s)
                            .OrderByDescending(g => g.Count())
                            .Select(g => $"{g.Key}={g.Count()}");
        var outOfSight = players.Count(p => p.IsOutOfSight);
        var line = $"{DateTime.Now:HH:mm:ss.fff} territory {Plugin.ClientStateHandler.TerritoryType} | You: {string.Join(",", your_status_ids)} | {players.Count} players ({outOfSight} party out of sight): {string.Join(", ", counts)}";
        File.AppendAllText(Path.Combine(Plugin.PluginInterface.GetPluginConfigDirectory(), LogFileName), line + Environment.NewLine);
    }

    #endregion
}
