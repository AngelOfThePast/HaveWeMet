using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace HaveWeMet;

public static class PvpRecord
{
    #region Fields

    public const string FrontlineAddon = "FrontlineRecord";
    public const string CrystallineConflictAddon = "MKSRecord";
    public const string RivalWingsAddon = "ManeuversRecord";
    public static readonly string[] AddonNames = [FrontlineAddon, CrystallineConflictAddon, RivalWingsAddon];
    private const int PlayerCountIndex = 23;
    private const int FirstPlayerIndex = 24;
    private const int ValuesPerPlayer = 20;
    private const int MaxPlayers = 72;
    private const int RowsEnd = FirstPlayerIndex + (MaxPlayers * ValuesPerPlayer);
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
    private const int TeamResultsAfterRows = 77;
    private const int FrontlineScoresAfterRows = 80;
    private const int RivalWingsTeamNamesAfterRows = 65;
    private const int WinningPlace = 0;
    private const char ScoreSeparator = '/';
    private const char TimeSeparator = ':';
    private const char PercentSign = '%';
    private const int SecondsPerMinute = 60;
    private const char FirstGlyph = (char)0xE000;
    private const char LastGlyph = (char)0xF8FF;

    #endregion

    #region Methods

    public static PvpResult? Parse(string addon_name, IReadOnlyList<AddonValue> values)
    {
        if (values.Count <= RowsEnd + FrontlineScoresAfterRows + FrontlineTeams || values[PlayerCountIndex].Number == 0)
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

    private static PvpResult ParseFrontline(IReadOnlyList<AddonValue> values)
    {
        var rows = IsShatter()
            ? ReadShatterRows(values)
            : ReadRows(values, start => Number(values, start + OccupationsOffset), splits_damage: false);
        var teams = Enumerable.Range(0, FrontlineTeams).ToList();
        var winner = teams.First(team => values[RowsEnd + TeamResultsAfterRows + team].Number == WinningPlace) + FirstTeam;
        var scores = teams.ToDictionary(team => team + FirstTeam, team => FrontlineScore(values[RowsEnd + FrontlineScoresAfterRows + team].Text));
        return new PvpResult(PvpMode.Frontline, winner, scores, rows);
    }

    private static PvpResult ParseCrystallineConflict(IReadOnlyList<AddonValue> values)
    {
        var rows = ReadRows(values, start => Seconds(values[start + CrystalTimeOffset].Text), splits_damage: false);
        var scores = Enumerable.Range(0, CrystallineConflictTeams)
            .ToDictionary(team => team + FirstTeam, team => Progress(values[RowsEnd + TeamResultsAfterRows + team].Text));
        var winner = scores.MaxBy(score => score.Value).Key;
        return new PvpResult(PvpMode.CrystallineConflict, winner, scores, rows);
    }

    private static PvpResult ParseRivalWings(IReadOnlyList<AddonValue> values)
    {
        var header = values[ResultHeaderIndex].Text;
        var winners = Enumerable.Range(0, RivalWingsTeams)
            .Where(team => header.StartsWith(values[RowsEnd + RivalWingsTeamNamesAfterRows + team].Text, StringComparison.Ordinal))
            .ToList();
        var winner = winners is [var team] ? team + FirstTeam : PvpStats.NoWinner;
        var rows = ReadRows(values, start => Number(values, start + CeruleumOffset), splits_damage: true);
        return new PvpResult(PvpMode.RivalWings, winner, [], rows);
    }

    private static bool IsShatter()
    {
        return (uint)Plugin.ClientStateHandler.TerritoryType == FieldsOfGlory;
    }

    private static List<PvpResultRow> ReadShatterRows(IReadOnlyList<AddonValue> values)
    {
        return ReadRows(values, _ => 0, splits_damage: false)
            .Select((row, index) => row with
            {
                DamageDealt = Number(values, FirstPlayerIndex + (index * ValuesPerPlayer) + ShatterDamageToPcsOffset),
                DamageToOther = Number(values, FirstPlayerIndex + (index * ValuesPerPlayer) + ShatterDamageToOtherOffset),
            })
            .ToList();
    }

    private static List<PvpResultRow> ReadRows(IReadOnlyList<AddonValue> values, Func<int, int> objective, bool splits_damage)
    {
        return Enumerable.Range(0, (int)values[PlayerCountIndex].Number)
            .Select(row => ReadRow(values, FirstPlayerIndex + (row * ValuesPerPlayer), objective, splits_damage))
            .ToList();
    }

    private static PvpResultRow ReadRow(IReadOnlyList<AddonValue> values, int start, Func<int, int> objective, bool splits_damage)
    {
        return new(WithoutGlyphs(values[start + NameOffset].Text), Sheets.GetWorldIdByName(WithoutGlyphs(values[start + WorldOffset].Text)), values[start + JobIconOffset].Number - JobIconBase,
            Number(values, start + TeamOffset) + FirstTeam, Number(values, start + KillsOffset), Number(values, start + DeathsOffset), Number(values, start + AssistsOffset),
            Number(values, start + (splits_damage ? DamageToPcsOffset : DamageDealtOffset)), Number(values, start + DamageTakenOffset), Number(values, start + HpRestoredOffset), objective(start),
            splits_damage ? Number(values, start + DamageToOtherOffset) : null);
    }

    private static int Number(IReadOnlyList<AddonValue> values, int index)
    {
        return (int)values[index].Number;
    }

    private static int FrontlineScore(string text)
    {
        return int.TryParse(text.Split(ScoreSeparator)[0], out var score) ? score : 0;
    }

    private static int Progress(string text)
    {
        return decimal.TryParse(text.TrimEnd(PercentSign), NumberStyles.Number, CultureInfo.InvariantCulture, out var percent) ? (int)(percent * PvpTeams.ProgressScale) : 0;
    }

    private static int Seconds(string text)
    {
        return text.Split(TimeSeparator) is [var minutes, var seconds] && int.TryParse(minutes, out var wholeMinutes) && int.TryParse(seconds, out var wholeSeconds)
            ? (wholeMinutes * SecondsPerMinute) + wholeSeconds
            : 0;
    }

    public static string WithoutGlyphs(string text)
    {
        return new string(text.Where(character => character is < FirstGlyph or > LastGlyph).ToArray()).Trim();
    }

    #endregion
}
