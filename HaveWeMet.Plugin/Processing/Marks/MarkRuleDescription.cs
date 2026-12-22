using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class MarkRuleDescription
{
    #region Fields

    private static readonly (MarkPlaces Place, string Name)[] PlaceNames =
    [
        (MarkPlaces.Overworld, "the overworld"),
        (MarkPlaces.FieldOps, "field ops"),
        (MarkPlaces.Duties, "duties"),
        (MarkPlaces.HighEndDuties, "high end duties"),
    ];

    private static readonly Dictionary<DutyCategory, string> CategoryNames = new()
    {
        [DutyCategory.Dungeon] = "any dungeon",
        [DutyCategory.Guildhest] = "any guildhest",
        [DutyCategory.Trial] = "any trial",
        [DutyCategory.ExtremeTrial] = "any Extreme trial",
        [DutyCategory.UnrealTrial] = "any Unreal trial",
        [DutyCategory.NormalRaid] = "any normal raid",
        [DutyCategory.SavageRaid] = "any Savage raid",
        [DutyCategory.AllianceRaid] = "any alliance raid",
        [DutyCategory.ChaoticAllianceRaid] = "any Chaotic alliance raid",
        [DutyCategory.UltimateRaid] = "any Ultimate raid",
        [DutyCategory.DeepDungeon] = "any deep dungeon",
        [DutyCategory.VariantCriterion] = "any Variant or Criterion dungeon",
        [DutyCategory.TreasureDungeon] = "any treasure dungeon",
        [DutyCategory.FieldOperation] = "any field operation",
        [DutyCategory.FieldOperationRaid] = "any field operation raid",
        [DutyCategory.PvP] = "any PvP match",
        [DutyCategory.GoldSaucer] = "any Gold Saucer duty",
        [DutyCategory.OceanFishing] = "any ocean fishing trip",
        [DutyCategory.Diadem] = "the Diadem",
        [DutyCategory.HuntTrain] = "a hunt",
        [DutyCategory.Fate] = "a FATE",
    };

    #endregion

    #region Methods

    public static string Of(MarkRule rule)
    {
        if (rule.Slots.All(s => s.Shape == NameplateMarkShape.None))
        {
            return "This rule doesn't show anything yet. Click a slot beside the name and pick a mark.";
        }

        if (rule.ShownIn == MarkPlaces.None)
        {
            return "This rule doesn't show anywhere yet. Check at least one place next to Shown In.";
        }

        if (rule.Type != MarkRuleType.Known && rule.Conditions.Count == 0)
        {
            return "This rule doesn't match anyone yet. Add a condition.";
        }

        return $"A player's name will have this rule's marks shown in {PlacesOf(rule)}, as long as {ReasonOf(rule)}.";
    }

    private static string PlacesOf(MarkRule rule)
    {
        if (rule.ShownIn == MarkPlaces.All)
        {
            return "all locations";
        }

        var places = PlaceNames.Where(p => (rule.ShownIn & p.Place) != MarkPlaces.None)
                               .Select(p => p.Name)
                               .ToList();
        if (places.Count == 1)
        {
            return places[0];
        }

        return $"{string.Join(", ", places.SkipLast(1))} and {places[^1]}";
    }

    private static string ReasonOf(MarkRule rule)
    {
        if (rule.Type == MarkRuleType.Known)
        {
            return "they're on your player list";
        }

        var verb = "been in";
        if (rule.Type == MarkRuleType.ClearedWith)
        {
            verb = "cleared";
        }

        var conditions = rule.Conditions.Select(DescribeCondition)
                                        .ToList();
        if (conditions.Count == 1)
        {
            return $"you've {verb} {conditions[0]}";
        }

        switch (rule.Resolution)
        {
            case MarkResolution.All:
            {
                return $"you've {verb} {string.Join(", and ", conditions)}";
            }
            case MarkResolution.AtLeast:
            {
                return $"you've {verb} at least {Math.Clamp(rule.AtLeast, 1, conditions.Count)} of these: {string.Join("; ", conditions)}";
            }
            default:
            {
                return $"you've {verb} {string.Join(", or ", conditions)}";
            }
        }
    }

    private static string DescribeCondition(MarkCondition condition)
    {
        var conditionText = $"{DutyOf(condition)} with them";
        if (condition.Count > 1)
        {
            return $"{conditionText} at least {condition.Count} times";
        }

        return conditionText;
    }

    private static string DutyOf(MarkCondition condition)
    {
        if (condition.RaidId != null)
        {
            return FieldOpRaids.Name(condition.RaidId.Value);
        }

        if (condition.TerritoryId != 0 && Sheets.TerritoryLookup.TryGetValue(condition.TerritoryId, out var dutyTerritory))
        {
            return DeepDungeonSets.RunName(condition.TerritoryId) ?? dutyTerritory.GetName();
        }

        return CategoryNames.GetValueOrDefault(condition.Category, DutyCategories.Name(condition.Category));
    }

    #endregion
}
