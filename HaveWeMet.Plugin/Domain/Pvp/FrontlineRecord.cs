using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public static class FrontlineRecord
{
    public const string AddonName = "FrontlineRecord";

    private const int YourTeamIndex = 0;
    private const int PlayerCountIndex = 23;
    private const int FirstPlayerIndex = 24;
    private const int ValuesPerPlayer = 20;
    private const int TeamOffset = 0;
    private const int NameOffset = 1;
    private const int JobIconOffset = 2;
    private const int WorldOffset = 3;
    private const int KillsOffset = 4;
    private const int DeathsOffset = 5;
    private const int DamageDealtOffset = 7;
    private const int DamageTakenOffset = 8;
    private const int HpRestoredOffset = 9;
    private const int ObjectiveOffset = 15;
    private const int AssistsOffset = 16;
    private const uint JobIconBase = 62100;
    private const int FirstTeam = 1;
    private const int TeamCount = 3;
    private const int PlacesAfterRows = 77;
    private const int ScoresAfterRows = 80;
    private const int WinningPlace = 0;
    private const char ScoreSeparator = '/';
    private const char FirstGlyph = (char)0xE000;
    private const char LastGlyph = (char)0xF8FF;

    public static PvpResult? Parse(IReadOnlyList<AddonValue> values)
    {
        if (values.Count <= PlayerCountIndex)
            return null;

        var playerCount = (int)values[PlayerCountIndex].Number;
        var rowsEnd = FirstPlayerIndex + (playerCount * ValuesPerPlayer);
        if (playerCount == 0 || values.Count < rowsEnd + ScoresAfterRows + TeamCount)
            return null;

        var rows = Enumerable.Range(0, playerCount)
            .Select(row => ReadRow(values, FirstPlayerIndex + (row * ValuesPerPlayer)))
            .ToList();
        var teams = Enumerable.Range(0, TeamCount).ToList();
        var winner = teams.First(team => values[rowsEnd + PlacesAfterRows + team].Number == WinningPlace) + FirstTeam;
        var scores = teams.ToDictionary(team => team + FirstTeam, team => ScoreOf(values[rowsEnd + ScoresAfterRows + team].Text));
        return new PvpResult(PvpMode.Frontline, (int)values[YourTeamIndex].Number, winner, scores, rows);
    }

    private static PvpResultRow ReadRow(IReadOnlyList<AddonValue> values, int start)
    {
        int Number(int offset) => (int)values[start + offset].Number;
        return new PvpResultRow(WithoutGlyphs(values[start + NameOffset].Text), Sheets.GetWorldIdByName(WithoutGlyphs(values[start + WorldOffset].Text)), values[start + JobIconOffset].Number - JobIconBase,
            Number(TeamOffset) + FirstTeam, Number(KillsOffset), Number(DeathsOffset), Number(AssistsOffset), Number(DamageDealtOffset), Number(DamageTakenOffset), Number(HpRestoredOffset), Number(ObjectiveOffset));
    }

    private static int ScoreOf(string text) => int.TryParse(text.Split(ScoreSeparator)[0], out var score) ? score : 0;

    private static string WithoutGlyphs(string text) => new(text.Where(character => character is < FirstGlyph or > LastGlyph).ToArray());
}
