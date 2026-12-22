using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public readonly record struct PvpTier(int Tier, int Rank)
{
    #region Fields

    private const string UnrankedName = "Unranked";
    private static readonly string[] TierNames = [UnrankedName, "Bronze", "Silver", "Gold", "Platinum", "Diamond", "Crystal", "Omega", "Ultima"];

    #endregion

    #region Methods

    public override string ToString()
    {
        return this.Tier switch
        {
            0 => UnrankedName,
            > 0 when this.Tier < TierNames.Length &&
                     this.Rank == 0 => TierNames[this.Tier],
            > 0 when this.Tier < TierNames.Length => $"{TierNames[this.Tier]} {this.Rank}",
            _ => $"Tier {this.Tier} {this.Rank}",
        };
    }

    #endregion
}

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
    private static readonly Dictionary<(string Name, uint WorldId), PvpTier> Seen = [];
    private static int SeenInEncounterId;

    #endregion

    #region Methods

    public static void Remember(int encounter_id, IReadOnlyList<AddonValue> values)
    {
        if (encounter_id != SeenInEncounterId)
        {
            Seen.Clear();
            SeenInEncounterId = encounter_id;
        }

        foreach (var start in Enumerable.Range(0, PlayersPerTeam)
                                        .Select(p => FirstPlayerIndex + (p * ValuesPerPlayer)))
        {
            if (start + RankOffset >= values.Count || values[start + NameOffset].Text.Length == 0)
            {
                continue;
            }

            var key = KeyOf(PvpResultsParser.WithoutGlyphs(values[start + NameOffset].Text), Sheets.GetWorldIdByName(PvpResultsParser.WithoutGlyphs(values[start + WorldOffset].Text)));
            Seen[key] = new PvpTier((int)values[start + TierOffset].Number, (int)values[start + RankOffset].Number);
        }
    }

    public static bool ShowedRanks(int encounter_id)
    {
        return encounter_id == SeenInEncounterId &&
               Seen.Values.Any(t => t.Rank > 0);
    }

    public static PvpTier? For(int encounter_id, PvpPlayerResult player_result)
    {
        return For(encounter_id, player_result.Name, player_result.WorldId);
    }

    public static PvpTier? For(int encounter_id, string player_name, uint world_id)
    {
        return encounter_id == SeenInEncounterId &&
               Seen.TryGetValue(KeyOf(player_name, world_id), out var tier) ? tier : null;
    }

    private static (string Name, uint WorldId) KeyOf(string player_name, uint world_id)
    {
        return (player_name.ToLowerInvariant(), world_id);
    }

    #endregion
}
