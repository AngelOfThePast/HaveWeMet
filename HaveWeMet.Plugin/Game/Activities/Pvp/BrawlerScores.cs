using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace HaveWeMet;

public static class BrawlerScores
{
    #region Fields

    public const string ResultsAddon = "KTGResult";
    private const int PlayerSlots = 4;
    private const int FirstSlotIndex = 6;
    private const int ValuesPerSlot = 8;
    private const int ContentIdLowOffset = 1;
    private const int ScoreOffset = 4;
    private const int HalfContentIdBits = 32;
    private const string NumberFormat = "N0";

    #endregion

    #region Update

    public static void Record(Encounter match, IReadOnlyList<AddonValue> values)
    {
        var scores = Parse(values);
        if (scores.Count == 0)
        {
            Plugin.PluginLog.Information("[Brawler] Couldn't read the results screen, so no scores were saved.");
            return;
        }

        if (scores.TryGetValue(Plugin.PlayerState.ContentId, out var yourScore))
        {
            match.MiscInt1 = yourScore;
            EncounterService.UpdateEncounter(match);
        }

        foreach (var playerEncounter in PlayerEncounterService.GetPlayerEncountersByEncounter(match.Id))
        {
            var player = ServiceContext.PlayerCacheService.GetPlayer(playerEncounter.PlayerId);
            if (player != null && scores.TryGetValue(player.ContentId, out var score))
            {
                RepositoryContext.PlayerEncounterRepository.SetBrawlerScore(playerEncounter.Id, score);
            }
        }

        Plugin.PluginLog.Information($"[Brawler] Saved {scores.Count} scores for encounter {match.Id}.");
    }

    private static Dictionary<ulong, int> Parse(IReadOnlyList<AddonValue> values)
    {
        if (values.Count < FirstSlotIndex + (PlayerSlots * ValuesPerSlot))
        {
            return [];
        }

        return Enumerable.Range(0, PlayerSlots)
                         .Select(s => FirstSlotIndex + (s * ValuesPerSlot))
                         .Select(s => (ContentId: ContentIdAt(values, s), Score: (int)values[s + ScoreOffset].Number))
                         .Where(s => s.ContentId != 0)
                         .DistinctBy(s => s.ContentId)
                         .ToDictionary(s => s.ContentId, s => s.Score);
    }

    private static ulong ContentIdAt(IReadOnlyList<AddonValue> values, int start)
    {
        return ((ulong)values[start].Number << HalfContentIdBits) | values[start + ContentIdLowOffset].Number;
    }

    #endregion

    #region Answers

    public static int? YourScore(Encounter match) => DutyCategories.IsKeyboundBrawler(match.TerritoryTypeId) ? match.MiscInt1 : null;

    public static int? Score(uint territory_id, PlayerEncounter player_encounter)
    {
        return DutyCategories.IsKeyboundBrawler(territory_id) ? player_encounter.MiscInt3 : null;
    }

    public static string Text(int? score) => score?.ToString(NumberFormat, CultureInfo.CurrentCulture) ?? string.Empty;

    #endregion
}
