using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class PvpMarkers
{
    #region Fields

    private static readonly Award[] Awards =
    [
        new(Mvp, EncounterMarker.Mvp, EncounterMarker.MatchMvp),
        new(row => row.HpRestored, EncounterMarker.BattleMedic, EncounterMarker.TopBattleMedic),
        new(row => (double)row.DamageTaken / Math.Max(row.Deaths, 1), EncounterMarker.Sturdy, EncounterMarker.Invincible),
        new(row => row.Kills, EncounterMarker.Killer, EncounterMarker.TopKiller),
        new(row => row.Assists, EncounterMarker.Assistant, EncounterMarker.TopAssistant),
        new(row => row.Objective, EncounterMarker.ObjectiveLeader, null),
    ];
    public static readonly EncounterMarker[] Medals =
    [
        EncounterMarker.PvpGod,
        EncounterMarker.PvpLegend, EncounterMarker.GuardianAngel, EncounterMarker.Immortal,
        EncounterMarker.MatchMvp, EncounterMarker.TopBattleMedic, EncounterMarker.Invincible, EncounterMarker.TopKiller, EncounterMarker.TopAssistant,
        EncounterMarker.Mvp, EncounterMarker.BattleMedic, EncounterMarker.Sturdy, EncounterMarker.Killer, EncounterMarker.Assistant, EncounterMarker.ObjectiveLeader,
    ];
    private static readonly HashSet<uint> MedalIds = Medals.Select(m => (uint)m)
                                                           .ToHashSet();

    #endregion

    #region Methods

    public static bool IsMedal(uint marker_id) => MedalIds.Contains(marker_id);

    public static Dictionary<PvpResultRow, List<EncounterMarker>> For(IReadOnlyList<PvpResultRow> rows)
    {
        var markers = rows.ToDictionary(r => r, _ => new List<EncounterMarker>());
        if (rows.Count == 0)
        {
            return markers;
        }

        foreach (var award in Awards)
        {
            Give(award, rows, markers);
        }

        foreach (var angel in rows.Where(r => r.Deaths == 0 &&
                                              markers[r].Contains(EncounterMarker.TopBattleMedic)))
        {
            Promote(markers[angel], EncounterMarker.TopBattleMedic, EncounterMarker.GuardianAngel);
        }

        foreach (var immortal in Immortals(rows, markers).ToList())
        {
            markers[immortal].Remove(EncounterMarker.Invincible);
            Promote(markers[immortal], EncounterMarker.Sturdy, EncounterMarker.Immortal);
        }

        foreach (var legend in rows.Where(r => r.Deaths == 0 &&
                                               markers[r].Contains(EncounterMarker.MatchMvp)))
        {
            Promote(markers[legend], EncounterMarker.MatchMvp, EncounterMarker.PvpLegend);
        }

        foreach (var god in Gods(rows))
        {
            Promote(markers[god], EncounterMarker.PvpLegend, EncounterMarker.PvpGod);
        }

        return markers;
    }

    private static double Mvp(PvpResultRow row)
    {
        return (double)Takedowns(row) / Math.Max(row.Deaths, 1);
    }

    private static int Takedowns(PvpResultRow row)
    {
        return row.Kills + row.Assists;
    }

    private static void Give(Award award, IReadOnlyList<PvpResultRow> rows, Dictionary<PvpResultRow, List<EncounterMarker>> markers)
    {
        var matchBest = rows.Max(award.Value);
        foreach (var team in rows.GroupBy(r => r.Team))
        {
            var teamBest = team.Max(award.Value);
            if (teamBest <= 0)
            {
                continue;
            }

            var marker = award.TopMarker is { } topMarker &&
                         teamBest == matchBest ? topMarker : award.TeamMarker;
            foreach (var row in team.Where(r => award.Value(r) == teamBest))
            {
                markers[row].Add(marker);
            }
        }
    }

    private static IEnumerable<PvpResultRow> Immortals(IReadOnlyList<PvpResultRow> rows, Dictionary<PvpResultRow, List<EncounterMarker>> markers)
    {
        return rows
        .GroupBy(r => r.Team)
        .SelectMany(t => t.Where(r => r.Deaths == 0 &&
                                      IsSturdy(markers[r]) &&
                                      r.DamageTaken == t.Max(teammate => teammate.DamageTaken)));
    }

    private static bool IsSturdy(List<EncounterMarker> markers)
    {
        return markers.Contains(EncounterMarker.Sturdy) ||
               markers.Contains(EncounterMarker.Invincible);
    }

    private static IEnumerable<PvpResultRow> Gods(IReadOnlyList<PvpResultRow> rows)
    {
        var mostTakedowns = rows.Max(Takedowns);
        return mostTakedowns == 0 ? [] : rows.Where(r => r.Deaths == 0 &&
                                                         Takedowns(r) == mostTakedowns);
    }

    private static void Promote(List<EncounterMarker> markers, EncounterMarker from, EncounterMarker to)
    {
        markers.Remove(from);
        markers.Add(to);
    }

    #endregion

    #region Nested Classes

    private readonly record struct Award(Func<PvpResultRow, double> Value, EncounterMarker TeamMarker, EncounterMarker? TopMarker);

    #endregion
}
