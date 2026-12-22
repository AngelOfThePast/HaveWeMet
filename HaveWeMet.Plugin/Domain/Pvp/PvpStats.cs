using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace HaveWeMet;

public static class PvpStats
{
    #region Fields

    public const int NoWinner = 0;
    private const string OccupationsName = "Occupations";
    private const string CrystalTimeName = "Time on Crystal";
    private const string CeruleumName = "Ceruleum";
    private const string ClaimTimeName = "Claim Time";
    private const string TimeFormat = @"m\:ss";
    private const string NumberFormat = "N0";
    private const uint OldBorderlandRuins = 376;
    private const uint BorderlandRuins = 1273;
    private const uint SealRock = 431;
    private const uint WorqorChirteh = 1313;
    private const int FirstTeam = 1;
    private const int FrontlineTeams = 3;
    private const int TwoTeams = 2;
    private static readonly Dictionary<uint, string> ObjectiveNames = new()
    {
        [OldBorderlandRuins] = OccupationsName,
        [BorderlandRuins] = OccupationsName,
        [SealRock] = OccupationsName,
        [WorqorChirteh] = ClaimTimeName,
    };
    private static readonly HashSet<uint> TimedObjectiveTerritories = [WorqorChirteh];

    #endregion

    #region Methods

    public static bool IsPvpMatch(this Encounter match)
    {
        return DutyCategories.Of(match.TerritoryTypeId) == DutyCategory.PvP;
    }

    public static int? YourTeam(Encounter match)
    {
        return match.IsPvpMatch() ? match.MiscInt1 : null;
    }

    public static int? WinningTeam(Encounter match)
    {
        return match.IsPvpMatch() ? match.MiscInt2 : null;
    }

    public static PvpScore? YourScore(Encounter match)
    {
        return match.IsPvpMatch() &&
               match.MiscInt3 is { } kills ? new PvpScore(kills, match.YourDeaths ?? 0, match.MiscInt4 ?? 0) : null;
    }

    public static int? TeamScore(Encounter match, int team)
    {
        return team switch
        {
            1 => match.MiscInt5,
            2 => match.MiscInt6,
            3 => match.MiscInt7,
            _ => null,
        };
    }

    public static int? Team(PlayerEncounter player_encounter)
    {
        return player_encounter.MiscInt1;
    }

    public static PvpScore? Score(PlayerEncounter player_encounter)
    {
        return player_encounter.MiscInt2 is { } kills ? new PvpScore(kills, player_encounter.Deaths ?? 0, player_encounter.MiscInt3 ?? 0) : null;
    }

    public static PvpStatistics? Statistics(PlayerEncounter player_encounter)
    {
        return player_encounter.MiscInt4 is { } damageDealt
            ? new PvpStatistics(damageDealt, player_encounter.MiscInt5 ?? 0, player_encounter.MiscInt6 ?? 0, player_encounter.MiscInt7, player_encounter.MiscInt8)
            : null;
    }

    public static string? ObjectiveName(uint territory_id)
    {
        return PvpModes.Of(territory_id) switch
        {
            PvpMode.CrystallineConflict => CrystalTimeName,
            PvpMode.RivalWings => CeruleumName,
            _ => ObjectiveNames.GetValueOrDefault(territory_id),
        };
    }

    public static string ObjectiveText(uint territory_id, int objective_score)
    {
        return IsTimedObjective(territory_id)
            ? TimeSpan.FromSeconds(objective_score).ToString(TimeFormat, CultureInfo.InvariantCulture)
            : objective_score.ToString(NumberFormat, CultureInfo.CurrentCulture);
    }

    private static bool IsTimedObjective(uint territory_id)
    {
        return PvpModes.Of(territory_id) == PvpMode.CrystallineConflict ||
               TimedObjectiveTerritories.Contains(territory_id);
    }

    public static void Record(Encounter match, PvpMatch finished_match)
    {
        var you = Plugin.ClientStateHandler.GetLocalPlayer();
        var yourResult = you == null ? null : finished_match.Players.FirstOrDefault(r => IsResultOf(r, you.Name, you.HomeWorld));
        if (yourResult != null)
        {
            match.MiscInt3 = yourResult.Kills;
            match.MiscInt4 = yourResult.Assists;
            match.YourDeaths = yourResult.Deaths;
        }

        match.MiscInt1 = yourResult?.Team;
        match.MiscInt2 = finished_match.WinningTeam;
        match.MiscInt5 = ScoreOf(finished_match, 1);
        match.MiscInt6 = ScoreOf(finished_match, 2);
        match.MiscInt7 = ScoreOf(finished_match, 3);
        match.IsRanked = match.IsRanked ||
                         PvpTiers.ShowedRanks(match.Id);
        EncounterService.UpdateEncounter(match);
        if (yourResult != null)
        {
            PlayerEncounterService.AddYourCharacter(match, yourResult.JobId, Plugin.ObjectCollection.LocalPlayer?.Level ?? 0);
        }

        var markers = PvpMarkers.For(finished_match.Players);
        foreach (var playerEncounter in PlayerEncounterService.GetPlayerEncountersByEncounter(match.Id))
        {
            if (PlayerResultOf(playerEncounter, finished_match) is not { } playerResult)
            {
                PlayerEncounterService.MarkLeftEarly(playerEncounter);
                continue;
            }

            RepositoryContext.PlayerEncounterRepository.SetDeathsAndMisc(playerEncounter.Id, playerResult.Deaths,
                [playerResult.Team, playerResult.Kills, playerResult.Assists, playerResult.DamageDealt, playerResult.DamageTaken, playerResult.HpRestored, playerResult.Objective, playerResult.DamageToOther, .. TierValues(match, playerResult, playerEncounter)]);
            PlayerEncounterService.AddMarkers(playerEncounter, markers[playerResult]);
        }
    }

    private static int?[] TierValues(Encounter match, PvpPlayerResult player_result, PlayerEncounter player_encounter)
    {
        if (!match.IsRanked)
        {
            return [null, null];
        }

        return PvpTiers.For(match.Id, player_result) is { } tier ? [tier.Tier, tier.Rank] : [player_encounter.MiscInt9, player_encounter.MiscInt10];
    }

    public static void SaveRanks(Encounter match)
    {
        if (!PvpTiers.ShowedRanks(match.Id))
        {
            return;
        }

        if (!match.IsRanked)
        {
            match.IsRanked = true;
            EncounterService.UpdateEncounter(match);
        }

        foreach (var playerEncounter in PlayerEncounterService.GetPlayerEncountersByEncounter(match.Id))
        {
            if (ServiceContext.PlayerCacheService.GetPlayer(playerEncounter.PlayerId) is { } rankedPlayer)
            {
                SaveTier(match, rankedPlayer, playerEncounter.Id);
            }
        }
    }

    public static void SaveTier(Encounter match, Player ranked_player, int player_encounter_id)
    {
        if (match.IsRanked &&
            PvpTiers.For(match.Id, ranked_player.Name, ranked_player.WorldId) is { } tier)
        {
            RepositoryContext.PlayerEncounterRepository.SetTier(player_encounter_id, tier.Tier, tier.Rank);
        }
    }

    public static PvpTier? Tier(PlayerEncounter player_encounter)
    {
        return player_encounter.MiscInt9 is { } tier ? new PvpTier(tier, player_encounter.MiscInt10 ?? 0) : null;
    }

    private static int? ScoreOf(PvpMatch finished_match, int team)
    {
        return finished_match.TeamScores.TryGetValue(team, out var score) ? score : null;
    }

    public static PvpOutcome? MatchResult(Encounter match, int? team, PvpScore? score)
    {
        return match.IsPvpMatch() ? new PvpOutcome(team is { } playerTeam ? Placing(match, playerTeam) : null, score, team != null &&
                                                                                                                      team == YourTeam(match)) : null;
    }

    public static PvpOutcome? YourMatchResult(Encounter match)
    {
        return MatchResult(match, YourTeam(match), YourScore(match));
    }

    public static PvpOutcome? MatchResult(Encounter match, PlayerEncounter player_encounter)
    {
        return MatchResult(match, Team(player_encounter), Score(player_encounter));
    }

    public static PvpPlacing? Placing(Encounter match, int team)
    {
        if (WinningTeam(match) == null ||
            PvpModes.Of(match.TerritoryTypeId) is not { } mode)
        {
            return null;
        }

        if (mode == PvpMode.RivalWings)
        {
            return WinningTeam(match) switch
            {
                NoWinner => PvpPlacing.Draw,
                var winner when winner == team => PvpPlacing.First,
                _ => PvpPlacing.Second,
            };
        }

        var teams = Enumerable.Range(FirstTeam, mode == PvpMode.Frontline ? FrontlineTeams : TwoTeams)
                              .ToList();
        var score = TeamScore(match, team) ?? 0;
        var place = teams.Count(o => o != team &&
                                     (TeamScore(match, o) ?? 0) > score);
        var isDraw = mode != PvpMode.Frontline &&
                     teams.Count(o => (TeamScore(match, o) ?? 0) == score) > 1;
        return isDraw ? PvpPlacing.Draw : (PvpPlacing)place;
    }

    public static List<int> TeamOrder(Encounter match, IEnumerable<int> teams)
    {
        var winningTeam = WinningTeam(match);
        var yourTeam = YourTeam(match);
        return teams.Distinct()
                    .OrderBy(t => t == winningTeam ? 0 : 1)
                    .ThenByDescending(t => TeamScore(match, t) ?? 0)
                    .ThenBy(t => t == yourTeam ? 0 : 1)
                    .ThenBy(t => t)
                    .ToList();
    }

    private static PvpPlayerResult? PlayerResultOf(PlayerEncounter player_encounter, PvpMatch finished_match)
    {
        return ServiceContext.PlayerCacheService.GetPlayer(player_encounter.PlayerId) is { } player
            ? finished_match.Players.FirstOrDefault(r => IsResultOf(r, player.Name, player.WorldId))
            : null;
    }

    private static bool IsResultOf(PvpPlayerResult player_result, string player_name, uint world_id)
    {
        return player_result.WorldId == world_id &&
               player_result.Name.Equals(player_name, StringComparison.OrdinalIgnoreCase);
    }

    #endregion
}
