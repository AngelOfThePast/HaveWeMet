using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Data;

namespace HaveWeMet.Domain;

public static class RaidStatusProbe
{
    private const long IntervalMilliseconds = 30000;
    private static long LastLogged;

    public static void Log(List<PlayerData> players, uint[] yourStatusIds, long now)
    {
        if (now - LastLogged < IntervalMilliseconds)
            return;

        LastLogged = now;
        var counts = players
            .SelectMany(player => player.StatusIds.Where(statusId => statusId != 0).Distinct())
            .GroupBy(statusId => statusId)
            .OrderByDescending(group => group.Count())
            .Select(group => $"{group.Key}={group.Count()}");
        var outOfSight = players.Count(player => player.IsOutOfSight);
        Plugin.PluginLog.Information($"[Raid Probe] You: {string.Join(",", yourStatusIds)} | {players.Count} players ({outOfSight} party out of sight): {string.Join(", ", counts)}");
    }
}
