using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace HaveWeMet;

public static class PvpStats
{
    #region Fields

    public const int NoWinner = 0;
    private const string TimeFormat = @"m\:ss";
    private const string NumberFormat = "N0";
    private const uint OldBorderlandRuins = 376;
    private const uint BorderlandRuins = 1273;
    private const uint SealRock = 431;
    private const uint WorqorChirteh = 1313;
    private const int FirstTeam = 1;
    private const int FrontlineTeams = 3;
    private const int TwoTeams = 2;

    #endregion

    #region Update

    public static void Record(Encounter match, PvpMatch finished_match)
    {
        var you = LocalPlayerReader.Read();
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
        match.IsRanked = match.IsRanked || PvpTiers.ShowedRanks(match.Id);
        EncounterService.UpdateEncounter(match);
        if (yourResult != null)
        {
            PlayerEncounterService.AddYourCharacter(match, yourResult.JobId, LocalPlayerReader.Level);
        }

        var markers = PvpMarkers.For(finished_match.Players);
        foreach (var playerEncounter in PlayerEncounterService.GetPlayerEncountersByEncounter(match.Id))
        {
            var playerResult = PlayerResultOf(playerEncounter, finished_match);
            if (playerResult == null)
            {
                PlayerEncounterService.MarkLeftEarly(playerEncounter);
            }
            else
            {
                RepositoryContext.PlayerEncounterRepository.SetDeathsAndMisc(playerEncounter.Id, playerResult.Deaths, SavedValues(match, playerResult, playerEncounter));
                PlayerEncounterService.AddMarkers(playerEncounter, markers[playerResult]);
            }
        }
    }

    private static int?[] SavedValues(Encounter match, PvpPlayerResult player_result, PlayerEncounter player_encounter)
    {
        return
        [
            player_result.Team, player_result.Kills, player_result.Assists, player_result.DamageDealt, player_result.DamageTaken, player_result.HpRestored, player_result.Objective, player_result.DamageToOther,
            .. TierValues(match, player_result, player_encounter),
        ];
    }

    private static int?[] TierValues(Encounter match, PvpPlayerResult player_result, PlayerEncounter player_encounter)
    {
        if (!match.IsRanked)
        {
            return [null, null];
        }

        var tier = PvpTiers.For(match.Id, player_result);
        return tier == null ? [player_encounter.MiscInt9, player_encounter.MiscInt10] : [tier.Value.Tier, tier.Value.Rank];
    }

    private static int? ScoreOf(PvpMatch finished_match, int team) => finished_match.TeamScores.TryGetValue(team, out var score) ? score : null;

    private static PvpPlayerResult? PlayerResultOf(PlayerEncounter player_encounter, PvpMatch finished_match)
    {
        var player = ServiceContext.PlayerCacheService.GetPlayer(player_encounter.PlayerId);
        return player == null ? null : finished_match.Players.FirstOrDefault(r => IsResultOf(r, player.Name, player.WorldId));
    }

    private static bool IsResultOf(PvpPlayerResult player_result, string player_name, uint world_id)
    {
        return player_result.WorldId == world_id && player_result.Name.Equals(player_name, StringComparison.OrdinalIgnoreCase);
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
            var rankedPlayer = ServiceContext.PlayerCacheService.GetPlayer(playerEncounter.PlayerId);
            if (rankedPlayer != null)
            {
                SaveTier(match, rankedPlayer, playerEncounter.Id);
            }
        }
    }

    public static void SaveTier(Encounter match, Player ranked_player, int player_encounter_id)
    {
        var tier = match.IsRanked ? PvpTiers.For(match.Id, ranked_player.Name, ranked_player.WorldId) : null;
        if (tier != null)
        {
            RepositoryContext.PlayerEncounterRepository.SetTier(player_encounter_id, tier.Value.Tier, tier.Value.Rank);
        }
    }

    #endregion

    #region Answers

    public static PvpStatistics? Statistics(PlayerEncounter player_encounter)
    {
        var damageDealt = player_encounter.MiscInt4;
        return damageDealt == null ? null : new PvpStatistics(damageDealt.Value, player_encounter.MiscInt5 ?? 0, player_encounter.MiscInt6 ?? 0, player_encounter.MiscInt7, player_encounter.MiscInt8);
    }

    public static string? ObjectiveName(uint territory_id)
    {
        return PvpModes.Of(territory_id) switch
        {
            PvpMode.CrystallineConflict => Language.TimeOnCrystal,
            PvpMode.RivalWings => Language.Ceruleum,
            _ => FrontlineObjectiveName(territory_id),
        };
    }

    private static string? FrontlineObjectiveName(uint territory_id)
    {
        return territory_id switch
        {
            OldBorderlandRuins or BorderlandRuins or SealRock => Language.Occupations,
            WorqorChirteh => Language.ClaimTime,
            _ => null,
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
        return PvpModes.Of(territory_id) == PvpMode.CrystallineConflict || territory_id == WorqorChirteh;
    }

    public static PvpTier? Tier(PlayerEncounter player_encounter)
    {
        var tier = player_encounter.MiscInt9;
        return tier == null ? null : new PvpTier(tier.Value, player_encounter.MiscInt10 ?? 0);
    }

    public static PvpOutcome? YourMatchResult(Encounter match) => MatchResult(match, YourTeam(match), YourScore(match));

    public static PvpScore? YourScore(Encounter match)
    {
        return match.IsPvpMatch() && match.MiscInt3 != null ? new PvpScore(match.MiscInt3.Value, match.YourDeaths ?? 0, match.MiscInt4 ?? 0) : null;
    }

    public static PvpOutcome? MatchResult(Encounter match, int? team, PvpScore? score)
    {
        if (!match.IsPvpMatch())
        {
            return null;
        }

        var placing = team == null ? null : Placing(match, team.Value);
        return new PvpOutcome(placing, score, team != null && team == YourTeam(match));
    }

    public static PvpOutcome? MatchResult(Encounter match, PlayerEncounter player_encounter)
    {
        return MatchResult(match, Team(player_encounter), Score(player_encounter));
    }

    public static PvpPlacing? Placing(Encounter match, int team)
    {
        var winningTeam = WinningTeam(match);
        var mode = PvpModes.Of(match.TerritoryTypeId);
        if (winningTeam == null || mode == null)
        {
            return null;
        }

        if (mode == PvpMode.RivalWings)
        {
            var winnerPlacing = winningTeam == team ? PvpPlacing.First : PvpPlacing.Second;
            return winningTeam == NoWinner ? PvpPlacing.Draw : winnerPlacing;
        }

        var teams = Enumerable.Range(FirstTeam, mode == PvpMode.Frontline ? FrontlineTeams : TwoTeams)
                              .ToList();
        var teamScore = TeamScore(match, team) ?? 0;
        var teamsAhead = teams.Count(t => t != team && (TeamScore(match, t) ?? 0) > teamScore);
        var isDraw = mode != PvpMode.Frontline && teams.Count(t => (TeamScore(match, t) ?? 0) == teamScore) > 1;
        return isDraw ? PvpPlacing.Draw : (PvpPlacing)teamsAhead;
    }

    public static int? Team(PlayerEncounter player_encounter) => player_encounter.MiscInt1;

    public static PvpScore? Score(PlayerEncounter player_encounter)
    {
        var kills = player_encounter.MiscInt2;
        return kills == null ? null : new PvpScore(kills.Value, player_encounter.Deaths ?? 0, player_encounter.MiscInt3 ?? 0);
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

    public static int? WinningTeam(Encounter match) => match.IsPvpMatch() ? match.MiscInt2 : null;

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

    public static int? YourTeam(Encounter match) => match.IsPvpMatch() ? match.MiscInt1 : null;

    public static bool IsPvpMatch(this Encounter match) => DutyCategories.Of(match.TerritoryTypeId) == DutyCategory.PvP;

    #endregion
}
