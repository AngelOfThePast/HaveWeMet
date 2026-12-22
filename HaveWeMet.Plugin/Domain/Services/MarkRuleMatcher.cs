using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class MarkRuleMatcher
{
    #region Methods

    public static PlayerMark[] MarksHere(Player marked_player)
    {
        return MarksIn(CurrentPlace(), marked_player);
    }

    public static PlayerMark[] MarksAnywhere(Player marked_player)
    {
        return MarksIn(MarkPlaces.All, marked_player);
    }

    private static PlayerMark[] MarksIn(MarkPlaces place, Player marked_player)
    {
        var marks = new PlayerMark[MarkRule.SlotCount];
        var rules = ServiceContext.ConfigService.GetConfig().MarkRules.ToList();
        if (rules.Count == 0)
        {
            return marks;
        }

        var counts = new DutyCounts(marked_player.Id);
        foreach (var rule in rules.Where(r => (r.ShownIn & place) != MarkPlaces.None))
        {
            if (!Matches(rule, counts))
            {
                continue;
            }

            for (var index = 0; index < MarkRule.SlotCount; index++)
            {
                if (marks[index].Slot.Shape != NameplateMarkShape.None)
                {
                    continue;
                }

                marks[index] = new PlayerMark(rule.Slots.ElementAtOrDefault(index), rule.Name);
            }
        }

        return marks;
    }

    private static MarkPlaces CurrentPlace()
    {
        var currentTerritory = Plugin.TerritoryWatcher.GetCurrentTerritory();
        if (currentTerritory == null)
        {
            return MarkPlaces.None;
        }

        if (DutyCategories.IsFieldOpVisit(currentTerritory.TerritoryId))
        {
            return MarkPlaces.FieldOps;
        }

        switch (currentTerritory.LocationType)
        {
            case LocationType.Overworld:
            {
                return MarkPlaces.Overworld;
            }
            case LocationType.Content:
            {
                return MarkPlaces.Duties;
            }
            case LocationType.HighEndContent:
            {
                return MarkPlaces.HighEndDuties;
            }
            default:
            {
                return MarkPlaces.None;
            }
        }
    }

    private static bool Matches(MarkRule rule, DutyCounts counts)
    {
        if (rule.Type == MarkRuleType.Known)
        {
            return true;
        }

        if (rule.Conditions.Count == 0)
        {
            return false;
        }

        var cleared = rule.Type == MarkRuleType.ClearedWith;
        var met = rule.Conditions.Count(c => counts.CountOf(c, cleared) >= Math.Max(c.Count, 1));
        switch (rule.Resolution)
        {
            case MarkResolution.All:
            {
                return met == rule.Conditions.Count;
            }
            case MarkResolution.AtLeast:
            {
                return met >= Math.Clamp(rule.AtLeast, 1, rule.Conditions.Count);
            }
            default:
            {
                return met > 0;
            }
        }
    }

    #endregion

    #region Nested Classes

    private class DutyCounts
    {
        #region Fields

        private readonly int PlayerId;
        private Dictionary<uint, (int Seen, int Cleared)>? ByDuty;
        private Dictionary<uint, (int Seen, int Cleared)>? ByRaid;
        private (int Hunts, int Fates)? OverworldEvents;

        #endregion

        #region Constructors

        public DutyCounts(int player_id)
        {
            this.PlayerId = player_id;
        }

        #endregion

        #region Methods

        public int CountOf(MarkCondition condition, bool counts_clears)
        {
            if (condition.Category == DutyCategory.HuntTrain || condition.Category == DutyCategory.Fate)
            {
                if (counts_clears)
                {
                    return 0;
                }

                this.OverworldEvents ??= RepositoryContext.PlayerEncounterRepository.GetOverworldEventCounts(this.PlayerId);
                if (condition.Category == DutyCategory.HuntTrain)
                {
                    return this.OverworldEvents.Value.Hunts;
                }

                return this.OverworldEvents.Value.Fates;
            }

            if (condition.RaidId != null)
            {
                return Pick(this.Raids().GetValueOrDefault(condition.RaidId.Value), counts_clears);
            }

            var duties = this.Duties();
            if (condition.TerritoryId != 0)
            {
                return Pick(duties.GetValueOrDefault(DeepDungeonSets.DutyTerritory(condition.TerritoryId)), counts_clears);
            }

            var count = duties.Where(d => DutyCategories.Of(d.Key) == condition.Category)
                              .Sum(d => Pick(d.Value, counts_clears));
            if (!counts_clears)
            {
                count -= FarmParties.AllRepeats.Where(r => r.PlayerId == this.PlayerId &&
                                                           r.IsAcrossDuties &&
                                                           DutyCategories.Of(r.TerritoryId) == condition.Category)
                                               .Sum(r => r.Count);
            }

            if (condition.Category == DutyCategory.FieldOperationRaid)
            {
                count += this.Raids().Values.Sum(r => Pick(r, counts_clears));
            }

            return count;
        }

        private Dictionary<uint, (int Seen, int Cleared)> Raids()
        {
            this.ByRaid ??= RepositoryContext.PlayerEncounterRepository.GetFieldOpRaidCounts(this.PlayerId);
            return this.ByRaid;
        }

        private Dictionary<uint, (int Seen, int Cleared)> Duties()
        {
            if (this.ByDuty != null)
            {
                return this.ByDuty;
            }

            this.ByDuty = RepositoryContext.PlayerEncounterRepository.GetDutyCounts(this.PlayerId)
                .GroupBy(d => DeepDungeonSets.DutyTerritory((uint)d.territory_type_id))
                .ToDictionary(g => g.Key, g => (Seen: g.Sum(d => d.seen), Cleared: g.Sum(d => d.cleared)));
            foreach (var repeat in FarmParties.AllRepeats.Where(r => r.PlayerId == this.PlayerId &&
                                                                     !r.IsAcrossDuties))
            {
                if (!this.ByDuty.TryGetValue(repeat.TerritoryId, out var duty))
                {
                    continue;
                }

                this.ByDuty[repeat.TerritoryId] = (duty.Seen - repeat.Count, duty.Cleared);
            }

            return this.ByDuty;
        }

        private static int Pick((int Seen, int Cleared) duty, bool counts_clears)
        {
            if (counts_clears)
            {
                return duty.Cleared;
            }

            return duty.Seen;
        }

        #endregion
    }

    #endregion
}
