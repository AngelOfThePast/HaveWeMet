using System;
using System.Linq;

namespace HaveWeMet;

public static class MarkRuleDescription
{
    #region Properties

    private static (MarkPlaces Place, string Name)[] PlaceNames =>
    [
        (MarkPlaces.Overworld, Language.MarkPlaceOverworld),
        (MarkPlaces.FieldOps, Language.MarkPlaceFieldOps),
        (MarkPlaces.Duties, Language.MarkPlaceDuties),
        (MarkPlaces.HighEndDuties, Language.MarkPlaceHighEndDuties),
    ];

    #endregion

    #region Answers

    public static string Of(MarkRule rule)
    {
        if (rule.Slots.All(s => s.Shape == NameplateMarkShape.None))
        {
            return Language.MarkRuleShowsNothing;
        }

        if (rule.ShownIn == MarkPlaces.None)
        {
            return Language.MarkRuleShownNowhere;
        }

        if (rule.Type != MarkRuleType.Known && rule.Conditions.Count == 0)
        {
            return Language.MarkRuleMatchesNobody;
        }

        return string.Format(Language.MarkRuleSentence, PlacesOf(rule), ReasonOf(rule));
    }

    private static string PlacesOf(MarkRule rule)
    {
        if (rule.ShownIn == MarkPlaces.All)
        {
            return Language.MarkPlaceAll;
        }

        var places = PlaceNames.Where(p => (rule.ShownIn & p.Place) != MarkPlaces.None)
                               .Select(p => p.Name)
                               .ToList();
        return places.Count == 1 ? places[0] : string.Format(Language.ListWithAnd, string.Join(Language.ListSeparator, places.SkipLast(1)), places[^1]);
    }

    private static string ReasonOf(MarkRule rule)
    {
        if (rule.Type == MarkRuleType.Known)
        {
            return Language.MarkReasonKnown;
        }

        var conditions = rule.Conditions.Select(DescribeCondition)
                                        .ToList();
        var isClearedWith = rule.Type == MarkRuleType.ClearedWith;
        if (rule.Resolution == MarkResolution.AtLeast && conditions.Count > 1)
        {
            var needed = Math.Clamp(rule.AtLeast, 1, conditions.Count);
            return string.Format(isClearedWith ? Language.MarkReasonClearedAtLeast : Language.MarkReasonSeenAtLeast, needed, string.Join("; ", conditions));
        }

        var separator = rule.Resolution == MarkResolution.All ? Language.MarkConditionsAnd : Language.MarkConditionsOr;
        return string.Format(isClearedWith ? Language.MarkReasonCleared : Language.MarkReasonSeen, string.Join(separator, conditions));
    }

    private static string DescribeCondition(MarkCondition condition)
    {
        return condition.Count > 1 ? string.Format(Language.MarkConditionWithCount, DutyOf(condition), condition.Count) : string.Format(Language.MarkCondition, DutyOf(condition));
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

        return AnyOf(condition.Category);
    }

    private static string AnyOf(DutyCategory category)
    {
        return category switch
        {
            DutyCategory.Dungeon => Language.AnyDungeon,
            DutyCategory.Guildhest => Language.AnyGuildhest,
            DutyCategory.Trial => Language.AnyTrial,
            DutyCategory.ExtremeTrial => Language.AnyExtremeTrial,
            DutyCategory.UnrealTrial => Language.AnyUnrealTrial,
            DutyCategory.NormalRaid => Language.AnyNormalRaid,
            DutyCategory.FierceRaid => Language.AnyFierceRaid,
            DutyCategory.SavageRaid => Language.AnySavageRaid,
            DutyCategory.AllianceRaid => Language.AnyAllianceRaid,
            DutyCategory.ChaoticAllianceRaid => Language.AnyChaoticAllianceRaid,
            DutyCategory.UltimateRaid => Language.AnyUltimateRaid,
            DutyCategory.DeepDungeon => Language.AnyDeepDungeon,
            DutyCategory.VariantCriterion => Language.AnyVariantCriterion,
            DutyCategory.TreasureDungeon => Language.AnyTreasureDungeon,
            DutyCategory.FieldOperation => Language.AnyFieldOperation,
            DutyCategory.FieldOperationRaid => Language.AnyFieldOperationRaid,
            DutyCategory.PvP => Language.AnyPvpMatch,
            DutyCategory.GoldSaucer => Language.AnyGoldSaucerDuty,
            DutyCategory.OceanFishing => Language.AnyOceanFishingTrip,
            DutyCategory.Diadem => Language.TheDiadem,
            DutyCategory.HuntTrain => Language.AnyHunt,
            DutyCategory.Fate => Language.AnyFate,
            DutyCategory.Crucible => Language.AnyCrucibleBoard,
            _ => DutyCategories.Name(category),
        };
    }

    #endregion
}
