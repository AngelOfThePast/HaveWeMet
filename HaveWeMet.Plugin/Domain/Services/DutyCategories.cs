using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Interface;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static class DutyCategories
{
    #region Fields

    private const uint KeyboundBrawlerId = 1359;
    private const uint DungeonsType = 2;
    private const uint GuildhestsType = 3;
    private const uint TrialsType = 4;
    private const uint RaidsType = 5;
    private const uint PvPType = 6;
    private const uint TreasureHuntType = 9;
    private const uint DisciplesOfTheLandType = 16;
    private const uint GoldSaucerType = 19;
    private const uint DeepDungeonsType = 21;
    private const uint LegacyDiademType = 23;
    private const uint EurekaType = 26;
    private const uint UltimateRaidsType = 28;
    private const uint BozjaType = 29;
    private const uint VariantCriterionType = 30;
    private const uint OceanFishingType = 31;
    private const uint ChaoticAllianceRaidType = 37;
    private const uint OccultCrescentType = 38;
    private const uint OceanFishingUse = 46;
    private const uint DiademUse = 47;
    private const uint EmoteIconId = 9;
    public const uint FateIconId = 61809;
    private const int AlliancePartyCount = 3;
    private const string ExtremeTag = "(Extreme)";
    private const string UnrealTag = "(Unreal)";
    private const string SavageTag = "(Savage)";
    private const string ChaoticTag = "(Chaotic)";
    private static readonly HashSet<string> FieldOperationRaidNames = new(StringComparer.OrdinalIgnoreCase)
    {
        "Delubrum Reginae",
        "Delubrum Reginae (Savage)",
    };
    private static readonly Dictionary<DutyCategory, string> Names = new()
    {
        [DutyCategory.Dungeon] = "Dungeon",
        [DutyCategory.Guildhest] = "Guildhest",
        [DutyCategory.Trial] = "Trial",
        [DutyCategory.ExtremeTrial] = "Extreme Trial",
        [DutyCategory.UnrealTrial] = "Unreal Trial",
        [DutyCategory.NormalRaid] = "Normal Raid",
        [DutyCategory.SavageRaid] = "Savage Raid",
        [DutyCategory.AllianceRaid] = "Alliance Raid",
        [DutyCategory.ChaoticAllianceRaid] = "Chaotic Alliance Raid",
        [DutyCategory.UltimateRaid] = "Ultimate Raid",
        [DutyCategory.DeepDungeon] = "Deep Dungeon",
        [DutyCategory.VariantCriterion] = "Variant & Criterion",
        [DutyCategory.TreasureDungeon] = "Treasure Dungeon",
        [DutyCategory.FieldOperation] = "Field Operation",
        [DutyCategory.FieldOperationRaid] = "Field Operation Raid",
        [DutyCategory.PvP] = "PvP",
        [DutyCategory.GoldSaucer] = "Gold Saucer",
        [DutyCategory.OceanFishing] = "Ocean Fishing",
        [DutyCategory.Diadem] = "Diadem",
        [DutyCategory.Other] = "Other",
        [DutyCategory.HuntTrain] = "The Hunt",
        [DutyCategory.Fate] = "Fates",
        [DutyCategory.ZoneVisit] = "In Passing",
        [DutyCategory.Interaction] = "Interactions",
    };

    #endregion

    #region Properties

    public static IReadOnlyList<DutyCategory> All { get; } = OtherLast(Enum.GetValues<DutyCategory>(), category => category).ToList();

    #endregion

    #region Methods

    public static IOrderedEnumerable<T> OtherLast<T>(IEnumerable<T> items, Func<T, DutyCategory> category_of)
    {
        return items.OrderBy(i => category_of(i) == DutyCategory.Other)
                    .ThenBy(category_of);
    }

    public static string Name(DutyCategory category)
    {
        return Names[category];
    }

    public static DutyCategory OfEncounter(Encounter encounter)
    {
        if (encounter.IsFateFarm)
        {
            return DutyCategory.Fate;
        }

        if (encounter.IsHuntTrain)
        {
            return DutyCategory.HuntTrain;
        }

        if (encounter.IsInteraction)
        {
            return DutyCategory.Interaction;
        }

        if (encounter.IsZoneVisit ||
            Sheets.TerritoryLookup.GetValueOrDefault(encounter.TerritoryTypeId)?.LocationType == LocationType.Overworld)
        {
            return DutyCategory.ZoneVisit;
        }

        return Of(encounter.TerritoryTypeId);
    }

    public static TagIconChoice Icon(DutyCategory category)
    {
        return category switch
        {
            DutyCategory.HuntTrain => new TagIconChoice(TagIconType.Game, HuntTrainLabel.HuntIconId),
            DutyCategory.Fate => new TagIconChoice(TagIconType.Game, FateIconId),
            DutyCategory.Interaction => new TagIconChoice(TagIconType.Game, EmoteIconId),
            DutyCategory.ZoneVisit => new TagIconChoice(TagIconType.Uld, UldIcon.Travel),
            DutyCategory.Other => new TagIconChoice(TagIconType.FontAwesome, (uint)FontAwesomeIcon.EllipsisH),
            _ => DutyTypeIcon(category),
        };
    }

    private static TagIconChoice DutyTypeIcon(DutyCategory category)
    {
        var iconId = IconContentType(category) is { } contentType ? DefaultTagCatalog.DutyTypeIcon(contentType) : 0;
        return iconId == 0 ? default : new TagIconChoice(TagIconType.Game, iconId);
    }

    private static uint? IconContentType(DutyCategory category)
    {
        return category switch
        {
            DutyCategory.Dungeon => DungeonsType,
            DutyCategory.Guildhest => GuildhestsType,
            DutyCategory.Trial or DutyCategory.ExtremeTrial or DutyCategory.UnrealTrial => TrialsType,
            DutyCategory.NormalRaid or DutyCategory.SavageRaid or DutyCategory.AllianceRaid or DutyCategory.ChaoticAllianceRaid => RaidsType,
            DutyCategory.UltimateRaid => UltimateRaidsType,
            DutyCategory.DeepDungeon => DeepDungeonsType,
            DutyCategory.VariantCriterion => VariantCriterionType,
            DutyCategory.TreasureDungeon => TreasureHuntType,
            DutyCategory.FieldOperation or DutyCategory.FieldOperationRaid => EurekaType,
            DutyCategory.PvP => PvPType,
            DutyCategory.GoldSaucer => GoldSaucerType,
            DutyCategory.OceanFishing => OceanFishingType,
            DutyCategory.Diadem => DisciplesOfTheLandType,
            _ => null,
        };
    }

    public static bool AllowsFirstToLeave(uint territory_id)
    {
        // Everyone is thrown out of a treasure dungeon together, so nobody leaves first.
        return AllowsMarkers(territory_id) &&
               Of(territory_id) != DutyCategory.TreasureDungeon;
    }

    public static bool AllowsMarkers(uint territory_id)
    {
        return Of(territory_id) is not (DutyCategory.FieldOperation or DutyCategory.FieldOperationRaid or DutyCategory.Diadem or DutyCategory.DeepDungeon or DutyCategory.PvP or DutyCategory.GoldSaucer);
    }

    public static bool IsFieldOpVisit(uint territory_id)
    {
        return Of(territory_id) == DutyCategory.FieldOperation;
    }

    public static bool IsFieldOp(uint territory_id)
    {
        return Of(territory_id) is DutyCategory.FieldOperation or DutyCategory.FieldOperationRaid;
    }

    public static bool HasSpecificDuties(DutyCategory category)
    {
        return category is not (DutyCategory.Diadem or DutyCategory.OceanFishing or DutyCategory.Other);
    }

    public static (ushort SortKey, uint RowId) FinderOrder(uint territory_id)
    {
        return DefaultTagCatalog.ContentFinderCondition(territory_id) is { } condition ? (condition.SortKey, condition.RowId) : (ushort.MaxValue, uint.MaxValue);
    }

    public static bool HasDeaths(DutyCategory category)
    {
        return category is not (DutyCategory.GoldSaucer or DutyCategory.OceanFishing);
    }

    public static bool IsKeyboundBrawler(uint territory_id)
    {
        return territory_id == KeyboundBrawlerId;
    }

    public static bool HasClears(uint territory_id)
    {
        return IsKeyboundBrawler(territory_id) ||
               HasClears(Of(territory_id));
    }

    public static bool HasClears(DutyCategory category)
    {
        return category is not (DutyCategory.GoldSaucer or DutyCategory.OceanFishing or DutyCategory.Diadem or DutyCategory.FieldOperation
            or DutyCategory.TreasureDungeon or DutyCategory.PvP or DutyCategory.Other);
    }

    public static DutyCategory Of(uint territory_id)
    {
        if (DefaultTagCatalog.ContentFinderCondition(territory_id) is not { } condition)
        {
            return DutyCategory.Other;
        }

        var dutyName = condition.Name.ExtractText();
        if (FieldOperationRaidNames.Contains(dutyName))
        {
            return DutyCategory.FieldOperationRaid;
        }

        return condition.ContentType.RowId switch
        {
            DungeonsType => DutyCategory.Dungeon,
            GuildhestsType => DutyCategory.Guildhest,
            TrialsType => TrialCategory(dutyName, condition.HighEndDuty),
            RaidsType => RaidCategory(dutyName, condition),
            PvPType => DutyCategory.PvP,
            GoldSaucerType => DutyCategory.GoldSaucer,
            DisciplesOfTheLandType => GatheringCategory(condition),
            LegacyDiademType => DutyCategory.Diadem,
            ChaoticAllianceRaidType => DutyCategory.ChaoticAllianceRaid,
            TreasureHuntType => DutyCategory.TreasureDungeon,
            DeepDungeonsType => DutyCategory.DeepDungeon,
            UltimateRaidsType => DutyCategory.UltimateRaid,
            VariantCriterionType => DutyCategory.VariantCriterion,
            EurekaType or BozjaType or OccultCrescentType => DutyCategory.FieldOperation,
            _ => DutyCategory.Other,
        };
    }

    private static DutyCategory TrialCategory(string duty_name, bool is_high_end)
    {
        if (HasTag(duty_name, UnrealTag))
        {
            return DutyCategory.UnrealTrial;
        }

        return is_high_end ||
               HasTag(duty_name, ExtremeTag) ? DutyCategory.ExtremeTrial : DutyCategory.Trial;
    }

    private static DutyCategory RaidCategory(string duty_name, ContentFinderCondition condition)
    {
        var isAlliance = condition.ContentMemberType.ValueNullable?.PartyCount >= AlliancePartyCount;
        if (isAlliance)
        {
            return condition.HighEndDuty ||
                   HasTag(duty_name, ChaoticTag) ? DutyCategory.ChaoticAllianceRaid : DutyCategory.AllianceRaid;
        }

        return condition.HighEndDuty ||
               HasTag(duty_name, SavageTag) ? DutyCategory.SavageRaid : DutyCategory.NormalRaid;
    }

    private static DutyCategory GatheringCategory(ContentFinderCondition condition)
    {
        return condition.TerritoryType.ValueNullable?.TerritoryIntendedUse.RowId switch
        {
            OceanFishingUse => DutyCategory.OceanFishing,
            DiademUse => DutyCategory.Diadem,
            _ => DutyCategory.Other,
        };
    }

    private static bool HasTag(string duty_name, string tag)
    {
        return duty_name.Contains(tag, StringComparison.OrdinalIgnoreCase);
    }

    #endregion
}
