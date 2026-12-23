using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class PvpTiers
{
    #region Fields

    public const string IntroductionAddon = "PvPMKSIntroduction";
    private const int FirstPlayerIndex = 5;
    private const int ValuesPerPlayer = 16;
    private const int PlayersPerTeam = 5;
    private const int NameOffset = 1;
    private const int WorldOffset = 7;
    private const int TierOffset = 13;
    private const int RankOffset = 14;

    #endregion

    #region Properties

    private static Dictionary<(string Name, uint WorldId), PvpTier> Seen { get; } = [];
    private static int SeenInEncounterId { get; set; }

    #endregion

    #region Update

    public static void Remember(int encounter_id, IReadOnlyList<AddonValue> values)
    {
        if (encounter_id != SeenInEncounterId)
        {
            Seen.Clear();
            SeenInEncounterId = encounter_id;
        }

        var filledStarts = Enumerable.Range(0, PlayersPerTeam)
                                     .Select(p => FirstPlayerIndex + (p * ValuesPerPlayer))
                                     .Where(s => s + RankOffset < values.Count && values[s + NameOffset].Text.Length > 0);
        foreach (var start in filledStarts)
        {
            var playerName = PvpResultsParser.WithoutGlyphs(values[start + NameOffset].Text);
            var worldId = Sheets.GetWorldIdByName(PvpResultsParser.WithoutGlyphs(values[start + WorldOffset].Text));
            Seen[KeyOf(playerName, worldId)] = new PvpTier((int)values[start + TierOffset].Number, (int)values[start + RankOffset].Number);
        }
    }

    #endregion

    #region Answers

    public static bool ShowedRanks(int encounter_id)
    {
        return encounter_id == SeenInEncounterId && Seen.Values.Any(t => t.Rank > 0);
    }

    public static PvpTier? For(int encounter_id, PvpPlayerResult player_result) => For(encounter_id, player_result.Name, player_result.WorldId);

    public static PvpTier? For(int encounter_id, string player_name, uint world_id)
    {
        return encounter_id == SeenInEncounterId && Seen.TryGetValue(KeyOf(player_name, world_id), out var tier) ? tier : null;
    }

    private static (string Name, uint WorldId) KeyOf(string player_name, uint world_id) => (player_name.ToLowerInvariant(), world_id);

    #endregion
}

public readonly record struct PvpTier(int Tier, int Rank)
{
    #region Answers

    public override string ToString()
    {
        var tierName = this.Tier switch
        {
            0 => Language.Unranked,
            1 => Language.BronzeTier,
            2 => Language.SilverTier,
            3 => Language.GoldTier,
            4 => Language.PlatinumTier,
            5 => Language.DiamondTier,
            6 => Language.CrystalTier,
            7 => Language.OmegaTier,
            8 => Language.UltimaTier,
            _ => string.Format(Language.UnknownTier, this.Tier),
        };
        return this.Tier == 0 || this.Rank == 0 ? tierName : string.Format(Language.TierWithRank, tierName, this.Rank);
    }

    #endregion
}
