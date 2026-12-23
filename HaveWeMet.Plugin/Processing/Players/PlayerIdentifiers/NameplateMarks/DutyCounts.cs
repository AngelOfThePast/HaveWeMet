using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public class DutyCounts
{
    #region Properties

    private int PlayerId { get; }

    private Dictionary<uint, (int Seen, int Cleared)> ByDuty => field ??= this.ReadDuties();

    private Dictionary<uint, (int Seen, int Cleared)> ByRaid => field ??= RepositoryContext.PlayerEncounterRepository.GetFieldOpRaidCounts(this.PlayerId);

    private (int Hunts, int Fates)? OverworldEvents => field ??= RepositoryContext.PlayerEncounterRepository.GetOverworldEventCounts(this.PlayerId);

    #endregion

    #region Constructors

    public DutyCounts(int player_id)
    {
        this.PlayerId = player_id;
    }

    #endregion

    #region Loading

    private Dictionary<uint, (int Seen, int Cleared)> ReadDuties()
    {
        var countsByDuty = RepositoryContext.PlayerEncounterRepository.GetDutyCounts(this.PlayerId)
                                                                      .GroupBy(d => DeepDungeonSets.DutyTerritory((uint)d.territory_type_id))
                                                                      .ToDictionary(g => g.Key, g => (Seen: g.Sum(d => d.seen), Cleared: g.Sum(d => d.cleared)));
        foreach (var repeat in RunGroups.AllRepeats.Where(r => r.PlayerId == this.PlayerId && !r.IsAcrossDuties && countsByDuty.ContainsKey(r.TerritoryId)))
        {
            var (seen, cleared) = countsByDuty[repeat.TerritoryId];
            countsByDuty[repeat.TerritoryId] = (seen - repeat.Count, cleared);
        }

        return countsByDuty;
    }

    #endregion

    #region Answers

    public int CountOf(MarkCondition condition, bool counts_clears)
    {
        if (condition.Category == DutyCategory.HuntTrain || condition.Category == DutyCategory.Fate)
        {
            return counts_clears ? 0 : this.CountOverworldEvents(condition.Category);
        }

        if (condition.RaidId != null)
        {
            return Pick(this.ByRaid.GetValueOrDefault(condition.RaidId.Value), counts_clears);
        }

        if (condition.TerritoryId != 0)
        {
            return Pick(this.ByDuty.GetValueOrDefault(DeepDungeonSets.DutyTerritory(condition.TerritoryId)), counts_clears);
        }

        return this.CountCategory(condition.Category, counts_clears);
    }

    private int CountOverworldEvents(DutyCategory category)
    {
        return category == DutyCategory.HuntTrain ? this.OverworldEvents!.Value.Hunts : this.OverworldEvents!.Value.Fates;
    }

    private int CountCategory(DutyCategory category, bool counts_clears)
    {
        var duties = this.ByDuty.Where(d => DutyCategories.Of(d.Key) == category)
                                .Sum(d => Pick(d.Value, counts_clears));
        var raids = category == DutyCategory.FieldOperationRaid ? this.ByRaid.Values.Sum(r => Pick(r, counts_clears)) : 0;
        var repeats = counts_clears ? 0 : RunGroups.AllRepeats.Where(r => r.PlayerId == this.PlayerId && r.IsAcrossDuties && DutyCategories.Of(r.TerritoryId) == category)
                                                              .Sum(r => r.Count);
        return duties + raids - repeats;
    }

    private static int Pick((int Seen, int Cleared) duty, bool counts_clears) => counts_clears ? duty.Cleared : duty.Seen;

    #endregion
}
