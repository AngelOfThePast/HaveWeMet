using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace HaveWeMet;

public static class PvpResultsParser
{
    #region Fields

    public const string FrontlineAddon = "FrontlineRecord";
    public const string CrystallineConflictAddon = "MKSRecord";
    public const string RivalWingsAddon = "ManeuversRecord";
    private const int PlayerCountIndex = 23;
    private const int FirstPlayerIndex = 24;
    private const int ValuesPerPlayer = 20;
    private const int MaxPlayers = 72;
    private const int PlayersEnd = FirstPlayerIndex + (MaxPlayers * ValuesPerPlayer);
    private const int TeamOffset = 0;
    private const int NameOffset = 1;
    private const int JobIconOffset = 2;
    private const int WorldOffset = 3;
    private const int KillsOffset = 4;
    private const int DeathsOffset = 5;
    private const int DamageDealtOffset = 7;
    private const int DamageTakenOffset = 8;
    private const int HpRestoredOffset = 9;
    private const int CrystalTimeOffset = 11;
    private const int ShatterDamageToPcsOffset = 12;
    private const int ShatterDamageToOtherOffset = 13;
    private const uint FieldsOfGlory = 554;
    private const int OccupationsOffset = 15;
    private const int AssistsOffset = 16;
    private const int DamageToPcsOffset = 17;
    private const int DamageToOtherOffset = 18;
    private const int CeruleumOffset = 19;
    private const int ResultHeaderIndex = 3;
    private const uint JobIconBase = 62100;
    private const int FirstTeam = 1;
    private const int FrontlineTeams = 3;
    private const int CrystallineConflictTeams = 2;
    private const int RivalWingsTeams = 2;
    private const int TeamResultsAfterPlayers = 77;
    private const int FrontlineScoresAfterPlayers = 80;
    private const int RivalWingsTeamNamesAfterPlayers = 65;
    private const int WinningPlace = 0;
    private const char ScoreSeparator = '/';
    private const char TimeSeparator = ':';
    private const char PercentSign = '%';
    private const int SecondsPerMinute = 60;
    private const char FirstGlyph = (char)0xE000;
    private const char LastGlyph = (char)0xF8FF;

    #endregion

    #region Properties

    public static string[] AddonNames { get; } = [FrontlineAddon, CrystallineConflictAddon, RivalWingsAddon];

    #endregion

    #region Answers

    public static PvpMatch? Parse(string addon_name, IReadOnlyList<AddonValue> values)
    {
        if (values.Count <= PlayersEnd + FrontlineScoresAfterPlayers + FrontlineTeams || values[PlayerCountIndex].Number == 0)
        {
            return null;
        }

        return addon_name switch
        {
            FrontlineAddon => ParseFrontline(values),
            CrystallineConflictAddon => ParseCrystallineConflict(values),
            RivalWingsAddon => ParseRivalWings(values),
            _ => null,
        };
    }

    private static PvpMatch ParseFrontline(IReadOnlyList<AddonValue> values)
    {
        var playerResults = (uint)Plugin.ClientStateHandler.TerritoryType == FieldsOfGlory
            ? ReadShatterPlayers(values)
            : ReadPlayers(values, start => Number(values, start + OccupationsOffset), splits_damage: false);
        var teams = Enumerable.Range(0, FrontlineTeams)
                              .ToList();
        var winner = teams.First(t => values[PlayersEnd + TeamResultsAfterPlayers + t].Number == WinningPlace) + FirstTeam;
        var scores = teams.ToDictionary(t => t + FirstTeam, t => FrontlineScore(values[PlayersEnd + FrontlineScoresAfterPlayers + t].Text));
        return new PvpMatch(PvpMode.Frontline, winner, scores, playerResults);
    }

    private static PvpMatch ParseCrystallineConflict(IReadOnlyList<AddonValue> values)
    {
        var playerResults = ReadPlayers(values, start => Seconds(values[start + CrystalTimeOffset].Text), splits_damage: false);
        var scores = Enumerable.Range(0, CrystallineConflictTeams)
                               .ToDictionary(t => t + FirstTeam, t => Progress(values[PlayersEnd + TeamResultsAfterPlayers + t].Text));
        var winner = scores.MaxBy(s => s.Value)
                           .Key;
        return new PvpMatch(PvpMode.CrystallineConflict, winner, scores, playerResults);
    }

    private static PvpMatch ParseRivalWings(IReadOnlyList<AddonValue> values)
    {
        var header = values[ResultHeaderIndex].Text;
        var winners = Enumerable.Range(0, RivalWingsTeams)
                                .Where(t => header.StartsWith(values[PlayersEnd + RivalWingsTeamNamesAfterPlayers + t].Text, StringComparison.Ordinal))
                                .ToList();
        var winner = winners.Count == 1 ? winners[0] + FirstTeam : PvpStats.NoWinner;
        var playerResults = ReadPlayers(values, start => Number(values, start + CeruleumOffset), splits_damage: true);
        return new PvpMatch(PvpMode.RivalWings, winner, [], playerResults);
    }

    private static List<PvpPlayerResult> ReadShatterPlayers(IReadOnlyList<AddonValue> values)
    {
        return ReadPlayers(values, _ => 0, splits_damage: false).Select((p, i) => WithShatterDamage(p, values, FirstPlayerIndex + (i * ValuesPerPlayer)))
                                                                .ToList();
    }

    private static PvpPlayerResult WithShatterDamage(PvpPlayerResult player_result, IReadOnlyList<AddonValue> values, int start)
    {
        return player_result with { DamageDealt = Number(values, start + ShatterDamageToPcsOffset), DamageToOther = Number(values, start + ShatterDamageToOtherOffset) };
    }

    private static List<PvpPlayerResult> ReadPlayers(IReadOnlyList<AddonValue> values, Func<int, int> objective, bool splits_damage)
    {
        return Enumerable.Range(0, (int)values[PlayerCountIndex].Number)
                         .Select(p => ReadPlayer(values, FirstPlayerIndex + (p * ValuesPerPlayer), objective, splits_damage))
                         .ToList();
    }

    private static PvpPlayerResult ReadPlayer(IReadOnlyList<AddonValue> values, int start, Func<int, int> objective, bool splits_damage)
    {
        var worldId = Sheets.GetWorldIdByName(WithoutGlyphs(values[start + WorldOffset].Text));
        var jobId = values[start + JobIconOffset].Number - JobIconBase;
        var damageDealt = Number(values, start + (splits_damage ? DamageToPcsOffset : DamageDealtOffset));
        int? damageToOther = splits_damage ? Number(values, start + DamageToOtherOffset) : null;
        return new PvpPlayerResult(
            WithoutGlyphs(values[start + NameOffset].Text),
            worldId,
            jobId,
            Number(values, start + TeamOffset) + FirstTeam,
            Number(values, start + KillsOffset),
            Number(values, start + DeathsOffset),
            Number(values, start + AssistsOffset),
            damageDealt,
            Number(values, start + DamageTakenOffset),
            Number(values, start + HpRestoredOffset),
            objective(start),
            damageToOther);
    }

    private static int Number(IReadOnlyList<AddonValue> values, int index) => (int)values[index].Number;

    private static int FrontlineScore(string score_text) => int.TryParse(score_text.Split(ScoreSeparator)[0], out var score) ? score : 0;

    private static int Progress(string progress_text)
    {
        var isNumber = decimal.TryParse(progress_text.TrimEnd(PercentSign), NumberStyles.Number, CultureInfo.InvariantCulture, out var percent);
        return isNumber ? (int)(percent * PvpTeams.ProgressScale) : 0;
    }

    private static int Seconds(string time_text)
    {
        var parts = time_text.Split(TimeSeparator);
        if (parts.Length != 2 || !int.TryParse(parts[0], out var minutes) || !int.TryParse(parts[1], out var seconds))
        {
            return 0;
        }

        return (minutes * SecondsPerMinute) + seconds;
    }

    public static string WithoutGlyphs(string addon_text)
    {
        var letters = addon_text.Where(c => c < FirstGlyph || c > LastGlyph)
                                .ToArray();
        return new string(letters).Trim();
    }

    #endregion
}
