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
        new(p => p.HpRestored, EncounterMarker.BattleMedic, EncounterMarker.TopBattleMedic),
        new(p => (double)p.DamageTaken / Math.Max(p.Deaths, 1), EncounterMarker.Sturdy, EncounterMarker.Invincible),
        new(p => p.Kills, EncounterMarker.Killer, EncounterMarker.TopKiller),
        new(p => p.Assists, EncounterMarker.Assistant, EncounterMarker.TopAssistant),
        new(p => p.Objective, EncounterMarker.ObjectiveLeader, null),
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

    public static Dictionary<PvpPlayerResult, List<EncounterMarker>> For(IReadOnlyList<PvpPlayerResult> player_results)
    {
        var markers = player_results.ToDictionary(r => r, _ => new List<EncounterMarker>());
        if (player_results.Count == 0)
        {
            return markers;
        }

        foreach (var award in Awards)
        {
            Give(award, player_results, markers);
        }

        foreach (var angel in player_results.Where(r => r.Deaths == 0 &&
                                                        markers[r].Contains(EncounterMarker.TopBattleMedic)))
        {
            Promote(markers[angel], EncounterMarker.TopBattleMedic, EncounterMarker.GuardianAngel);
        }

        foreach (var immortal in Immortals(player_results, markers).ToList())
        {
            markers[immortal].Remove(EncounterMarker.Invincible);
            Promote(markers[immortal], EncounterMarker.Sturdy, EncounterMarker.Immortal);
        }

        foreach (var legend in player_results.Where(r => r.Deaths == 0 &&
                                                         markers[r].Contains(EncounterMarker.MatchMvp)))
        {
            Promote(markers[legend], EncounterMarker.MatchMvp, EncounterMarker.PvpLegend);
        }

        foreach (var god in Gods(player_results))
        {
            Promote(markers[god], EncounterMarker.PvpLegend, EncounterMarker.PvpGod);
        }

        return markers;
    }

    private static double Mvp(PvpPlayerResult player_result)
    {
        return (double)Takedowns(player_result) / Math.Max(player_result.Deaths, 1);
    }

    private static int Takedowns(PvpPlayerResult player_result)
    {
        return player_result.Kills + player_result.Assists;
    }

    private static void Give(Award award, IReadOnlyList<PvpPlayerResult> player_results, Dictionary<PvpPlayerResult, List<EncounterMarker>> markers)
    {
        var matchBest = player_results.Max(award.Value);
        foreach (var team in player_results.GroupBy(r => r.Team))
        {
            var teamBest = team.Max(award.Value);
            if (teamBest <= 0)
            {
                continue;
            }

            var marker = award.TopMarker is { } topMarker &&
                         teamBest == matchBest ? topMarker : award.TeamMarker;
            foreach (var bestPlayer in team.Where(r => award.Value(r) == teamBest))
            {
                markers[bestPlayer].Add(marker);
            }
        }
    }

    private static IEnumerable<PvpPlayerResult> Immortals(IReadOnlyList<PvpPlayerResult> player_results, Dictionary<PvpPlayerResult, List<EncounterMarker>> markers)
    {
        return player_results
        .GroupBy(r => r.Team)
        .SelectMany(t => t.Where(r => r.Deaths == 0 &&
                                      IsSturdy(markers[r]) &&
                                      r.DamageTaken == t.Max(m => m.DamageTaken)));
    }

    private static bool IsSturdy(List<EncounterMarker> markers)
    {
        return markers.Contains(EncounterMarker.Sturdy) ||
               markers.Contains(EncounterMarker.Invincible);
    }

    private static IEnumerable<PvpPlayerResult> Gods(IReadOnlyList<PvpPlayerResult> player_results)
    {
        var mostTakedowns = player_results.Max(Takedowns);
        return mostTakedowns == 0 ? [] : player_results.Where(r => r.Deaths == 0 &&
                                                                   Takedowns(r) == mostTakedowns);
    }

    private static void Promote(List<EncounterMarker> markers, EncounterMarker from, EncounterMarker to)
    {
        markers.Remove(from);
        markers.Add(to);
    }

    #endregion

    #region Nested Classes

    private readonly record struct Award(Func<PvpPlayerResult, double> Value, EncounterMarker TeamMarker, EncounterMarker? TopMarker);

    #endregion
}
