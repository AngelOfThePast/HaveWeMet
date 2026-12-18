using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using HaveWeMet.Data;

namespace HaveWeMet.Domain;

public static class RaidStatusProbe
{
    #region Fields

    private const long IntervalMilliseconds = 30000;
    private const string LogFileName = "raid-status-probe.log";
    private static long LastLogged;

    #endregion

    #region Methods

    public static void Log(List<PlayerData> players, uint[] yourStatusIds, long now)
    {
        if (now - LastLogged < IntervalMilliseconds)
        {
            return;
        }

        LastLogged = now;
        var counts = players
            .SelectMany(player => player.StatusIds.Where(statusId => statusId != 0).Distinct())
            .GroupBy(statusId => statusId)
            .OrderByDescending(group => group.Count())
            .Select(group => $"{group.Key}={group.Count()}");
        var outOfSight = players.Count(player => player.IsOutOfSight);
        var line = $"{DateTime.Now:HH:mm:ss.fff} territory {Plugin.ClientStateHandler.TerritoryType} | You: {string.Join(",", yourStatusIds)} | {players.Count} players ({outOfSight} party out of sight): {string.Join(", ", counts)}";
        File.AppendAllText(Path.Combine(Plugin.PluginInterface.GetPluginConfigDirectory(), LogFileName), line + Environment.NewLine);
    }

    #endregion
}
