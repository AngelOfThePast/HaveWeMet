using System;
using System.Linq;

namespace HaveWeMet;

public static class MarkRuleMatcher
{
    #region Answers

    public static PlayerMark[] MarksHere(Player marked_player) => MarksIn(CurrentPlace(), marked_player);

    public static PlayerMark[] MarksAnywhere(Player marked_player) => MarksIn(MarkPlaces.All, marked_player);

    private static PlayerMark[] MarksIn(MarkPlaces place, Player marked_player)
    {
        var marks = new PlayerMark[MarkRule.SlotCount];
        var counts = new DutyCounts(marked_player.Id);
        var matchingRules = ServiceContext.ConfigService.GetConfig().MarkRules.ToList()
                                                                              .Where(r => (r.ShownIn & place) != MarkPlaces.None && Matches(r, counts));
        foreach (var rule in matchingRules)
        {
            foreach (var index in Enumerable.Range(0, MarkRule.SlotCount).Where(i => marks[i].Slot.Shape == NameplateMarkShape.None))
            {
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

        return currentTerritory.LocationType switch
        {
            LocationType.Overworld => MarkPlaces.Overworld,
            LocationType.Content => MarkPlaces.Duties,
            LocationType.HighEndContent => MarkPlaces.HighEndDuties,
            _ => MarkPlaces.None,
        };
    }

    private static bool Matches(MarkRule rule, DutyCounts counts)
    {
        if (rule.Type == MarkRuleType.Known || rule.Conditions.Count == 0)
        {
            return rule.Type == MarkRuleType.Known;
        }

        var countsClears = rule.Type == MarkRuleType.ClearedWith;
        var metCount = rule.Conditions.Count(c => counts.CountOf(c, countsClears) >= Math.Max(c.Count, 1));
        return rule.Resolution switch
        {
            MarkResolution.All => metCount == rule.Conditions.Count,
            MarkResolution.AtLeast => metCount >= Math.Clamp(rule.AtLeast, 1, rule.Conditions.Count),
            _ => metCount > 0,
        };
    }

    #endregion
}
