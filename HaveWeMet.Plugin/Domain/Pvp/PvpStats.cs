using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using HaveWeMet.Extensions;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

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

    public static bool IsPvpMatch(this Encounter encounter) => DutyCategories.Of(encounter.TerritoryTypeId) == DutyCategory.PvP;

    public static int? YourTeam(Encounter encounter) => encounter.IsPvpMatch() ? encounter.MiscInt1 : null;

    public static int? WinningTeam(Encounter encounter) => encounter.IsPvpMatch() ? encounter.MiscInt2 : null;

    public static PvpScore? YourScore(Encounter encounter) =>
        encounter.IsPvpMatch() && encounter.MiscInt3 is { } kills ? new PvpScore(kills, encounter.YourDeaths ?? 0, encounter.MiscInt4 ?? 0) : null;

    public static int? TeamScore(Encounter encounter, int team) => team switch
    {
        1 => encounter.MiscInt5,
        2 => encounter.MiscInt6,
        3 => encounter.MiscInt7,
        _ => null,
    };

    public static int? Team(PlayerEncounter playerEncounter) => playerEncounter.MiscInt1;

    public static PvpScore? Score(PlayerEncounter playerEncounter) =>
        playerEncounter.MiscInt2 is { } kills ? new PvpScore(kills, playerEncounter.Deaths ?? 0, playerEncounter.MiscInt3 ?? 0) : null;

    public static PvpStatistics? Statistics(PlayerEncounter playerEncounter) =>
        playerEncounter.MiscInt4 is { } damageDealt
            ? new PvpStatistics(damageDealt, playerEncounter.MiscInt5 ?? 0, playerEncounter.MiscInt6 ?? 0, playerEncounter.MiscInt7, playerEncounter.MiscInt8)
            : null;

    public static string? ObjectiveName(uint territoryId) => PvpModes.Of(territoryId) switch
    {
        PvpMode.CrystallineConflict => CrystalTimeName,
        PvpMode.RivalWings => CeruleumName,
        _ => ObjectiveNames.GetValueOrDefault(territoryId),
    };

    public static string ObjectiveText(uint territoryId, int value) =>
        IsTimedObjective(territoryId)
            ? TimeSpan.FromSeconds(value).ToString(TimeFormat, CultureInfo.InvariantCulture)
            : value.ToString(NumberFormat, CultureInfo.CurrentCulture);

    private static bool IsTimedObjective(uint territoryId) =>
        PvpModes.Of(territoryId) == PvpMode.CrystallineConflict || TimedObjectiveTerritories.Contains(territoryId);

    public static void Record(Encounter encounter, PvpResult result)
    {
        var you = Plugin.ClientStateHandler.GetLocalPlayer();
        var yourRow = you == null ? null : result.Rows.FirstOrDefault(row => IsRowOf(row, you.Name, you.HomeWorld));
        if (yourRow != null)
        {
            encounter.MiscInt3 = yourRow.Kills;
            encounter.MiscInt4 = yourRow.Assists;
            encounter.YourDeaths = yourRow.Deaths;
        }

        encounter.MiscInt1 = yourRow?.Team;
        encounter.MiscInt2 = result.WinningTeam;
        encounter.MiscInt5 = ScoreOf(result, 1);
        encounter.MiscInt6 = ScoreOf(result, 2);
        encounter.MiscInt7 = ScoreOf(result, 3);
        encounter.IsRanked = encounter.IsRanked || PvpTiers.ShowedRanks(encounter.Id);
        EncounterService.UpdateEncounter(encounter);
        if (yourRow != null)
        {
            PlayerEncounterService.AddYourCharacter(encounter, yourRow.JobId, Plugin.ObjectCollection.LocalPlayer?.Level ?? 0);
        }

        var markers = PvpMarkers.For(result.Rows);
        foreach (var playerEncounter in PlayerEncounterService.GetPlayerEncountersByEncounter(encounter.Id))
        {
            if (RowOf(playerEncounter, result) is not { } row)
            {
                PlayerEncounterService.MarkLeftEarly(playerEncounter);
                continue;
            }

            RepositoryContext.PlayerEncounterRepository.SetDeathsAndMisc(playerEncounter.Id, row.Deaths,
                [row.Team, row.Kills, row.Assists, row.DamageDealt, row.DamageTaken, row.HpRestored, row.Objective, row.DamageToOther, .. TierValues(encounter, row, playerEncounter)]);
            PlayerEncounterService.AddMarkers(playerEncounter, markers[row]);
        }
    }

    private static int?[] TierValues(Encounter encounter, PvpResultRow row, PlayerEncounter playerEncounter)
    {
        if (!encounter.IsRanked)
        {
            return [null, null];
        }

        return PvpTiers.For(encounter.Id, row) is { } tier ? [tier.Tier, tier.Rank] : [playerEncounter.MiscInt9, playerEncounter.MiscInt10];
    }

    public static void SaveRanks(Encounter encounter)
    {
        if (!PvpTiers.ShowedRanks(encounter.Id))
        {
            return;
        }

        if (!encounter.IsRanked)
        {
            encounter.IsRanked = true;
            EncounterService.UpdateEncounter(encounter);
        }

        foreach (var playerEncounter in PlayerEncounterService.GetPlayerEncountersByEncounter(encounter.Id))
        {
            if (ServiceContext.PlayerCacheService.GetPlayer(playerEncounter.PlayerId) is { } player)
            {
                SaveTier(encounter, player, playerEncounter.Id);
            }
        }
    }

    public static void SaveTier(Encounter encounter, Player player, int playerEncounterId)
    {
        if (encounter.IsRanked && PvpTiers.For(encounter.Id, player.Name, player.WorldId) is { } tier)
        {
            RepositoryContext.PlayerEncounterRepository.SetTier(playerEncounterId, tier.Tier, tier.Rank);
        }
    }

    public static PvpTier? Tier(PlayerEncounter playerEncounter) =>
        playerEncounter.MiscInt9 is { } tier ? new PvpTier(tier, playerEncounter.MiscInt10 ?? 0) : null;

    private static int? ScoreOf(PvpResult result, int team) => result.TeamScores.TryGetValue(team, out var score) ? score : null;

    public static PvpMatchResult? MatchResult(Encounter encounter, int? team, PvpScore? score) =>
        encounter.IsPvpMatch() ? new PvpMatchResult(team is { } playerTeam ? Placing(encounter, playerTeam) : null, score, team != null && team == YourTeam(encounter)) : null;

    public static PvpMatchResult? YourMatchResult(Encounter encounter) => MatchResult(encounter, YourTeam(encounter), YourScore(encounter));

    public static PvpMatchResult? MatchResult(Encounter encounter, PlayerEncounter playerEncounter) => MatchResult(encounter, Team(playerEncounter), Score(playerEncounter));

    public static PvpPlacing? Placing(Encounter encounter, int team)
    {
        if (WinningTeam(encounter) == null || PvpModes.Of(encounter.TerritoryTypeId) is not { } mode)
        {
            return null;
        }

        if (mode == PvpMode.RivalWings)
        {
            return WinningTeam(encounter) switch
            {
                NoWinner => PvpPlacing.Draw,
                var winner when winner == team => PvpPlacing.First,
                _ => PvpPlacing.Second,
            };
        }

        var teams = Enumerable.Range(FirstTeam, TeamCount(mode)).ToList();
        var score = TeamScore(encounter, team) ?? 0;
        var place = teams.Count(other => other != team && (TeamScore(encounter, other) ?? 0) > score);
        var isDraw = mode != PvpMode.Frontline && teams.Count(other => (TeamScore(encounter, other) ?? 0) == score) > 1;
        return isDraw ? PvpPlacing.Draw : (PvpPlacing)place;
    }

    private static int TeamCount(PvpMode mode) => mode == PvpMode.Frontline ? FrontlineTeams : TwoTeams;

    public static List<int> TeamOrder(Encounter encounter, IEnumerable<int> teams)
    {
        var winningTeam = WinningTeam(encounter);
        var yourTeam = YourTeam(encounter);
        return teams.Distinct()
            .OrderBy(team => team == winningTeam ? 0 : 1)
            .ThenByDescending(team => TeamScore(encounter, team) ?? 0)
            .ThenBy(team => team == yourTeam ? 0 : 1)
            .ThenBy(team => team)
            .ToList();
    }

    private static PvpResultRow? RowOf(PlayerEncounter playerEncounter, PvpResult result) =>
        ServiceContext.PlayerCacheService.GetPlayer(playerEncounter.PlayerId) is { } player
            ? result.Rows.FirstOrDefault(row => IsRowOf(row, player.Name, player.WorldId))
            : null;

    private static bool IsRowOf(PvpResultRow row, string name, uint worldId) =>
        row.WorldId == worldId && row.Name.Equals(name, StringComparison.OrdinalIgnoreCase);

    #endregion
}
