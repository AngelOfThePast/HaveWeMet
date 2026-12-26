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
    private const uint FinalVerseType = 39;
    private const uint CrucibleType = 40;
    private const uint OceanFishingUse = 46;
    private const uint DiademUse = 47;
    private const uint EmoteIconId = 9;
    public const uint FateIconId = 61809;
    private const int AlliancePartyCount = 3;
    private const int FieldOpPartyCount = 72;
    private const string ExtremeTag = "(Extreme)";
    private const string UnrealTag = "(Unreal)";
    private const string SavageTag = "(Savage)";
    private const string FierceTag = "(Fierce)";
    private const string ChaoticTag = "(Chaotic)";

    #endregion

    #region Properties

    private static HashSet<string> FieldOperationRaidNames { get; } = new(StringComparer.OrdinalIgnoreCase)
    {
        "Delubrum Reginae",
        "Delubrum Reginae (Savage)",
    };

    // The game's kinds of duty that stay under Other: quest battles, novice training, seasonal events and the Masked Carnivale.
    private static HashSet<uint> TypesLeftAsOther { get; } = [0, 7, 20, 22, 27];

    private static HashSet<DutyCategory> TypesWithoutMarkers { get; } = [DutyCategory.FieldOperation, DutyCategory.FieldOperationRaid, DutyCategory.Diadem, DutyCategory.DeepDungeon, DutyCategory.PvP, DutyCategory.GoldSaucer];
    private static HashSet<DutyCategory> TypesWithoutClears { get; } = [DutyCategory.GoldSaucer, DutyCategory.OceanFishing, DutyCategory.Diadem, DutyCategory.FieldOperation, DutyCategory.TreasureDungeon, DutyCategory.PvP, DutyCategory.Other];
    private static HashSet<DutyCategory> TypesWithoutDuties { get; } = [DutyCategory.Diadem, DutyCategory.OceanFishing, DutyCategory.Other];

    // Fierce raids come with Evercold, so they aren't a choice anywhere until the game has one.
    public static IReadOnlyList<DutyCategory> All { get; } = OtherLast(Enum.GetValues<DutyCategory>(), c => c).Where(c => c != DutyCategory.FierceRaid || HasFierceRaids())
                                                                                                              .ToList();

    #endregion

    #region Answers

    public static IOrderedEnumerable<T> OtherLast<T>(IEnumerable<T> items, Func<T, DutyCategory> category_of)
    {
        return items.OrderBy(i => category_of(i) == DutyCategory.Other)
                    .ThenBy(i => ListOrder(category_of(i)));
    }

    // Duty types are listed in the order they were added, except Fierce raids, which go between Normal and Savage.
    public static (DutyCategory Place, DutyCategory Category) ListOrder(DutyCategory category)
    {
        return (category == DutyCategory.FierceRaid ? DutyCategory.NormalRaid : category, category);
    }

    private static bool HasFierceRaids()
    {
        return Plugin.DataManager.GetExcelSheet<ContentFinderCondition>().Any(d => HasTag(d.Name.ExtractText(), FierceTag));
    }

    public static string Name(DutyCategory category)
    {
        return category switch
        {
            DutyCategory.Dungeon => Language.DungeonDutyType,
            DutyCategory.Guildhest => Language.GuildhestDutyType,
            DutyCategory.Trial => Language.TrialDutyType,
            DutyCategory.ExtremeTrial => Language.ExtremeTrialDutyType,
            DutyCategory.UnrealTrial => Language.UnrealTrialDutyType,
            DutyCategory.NormalRaid => Language.NormalRaidDutyType,
            DutyCategory.FierceRaid => Language.FierceRaidDutyType,
            DutyCategory.SavageRaid => Language.SavageRaidDutyType,
            DutyCategory.AllianceRaid => Language.AllianceRaidDutyType,
            DutyCategory.ChaoticAllianceRaid => Language.ChaoticAllianceRaidDutyType,
            DutyCategory.UltimateRaid => Language.UltimateRaidDutyType,
            DutyCategory.DeepDungeon => Language.DeepDungeonDutyType,
            DutyCategory.VariantCriterion => Language.VariantCriterionDutyType,
            DutyCategory.TreasureDungeon => Language.TreasureDungeonDutyType,
            DutyCategory.FieldOperation => Language.FieldOperationDutyType,
            DutyCategory.FieldOperationRaid => Language.FieldOperationRaidDutyType,
            DutyCategory.PvP => Language.PvpDutyType,
            DutyCategory.GoldSaucer => Language.GoldSaucerDutyType,
            DutyCategory.OceanFishing => Language.OceanFishingDutyType,
            DutyCategory.Diadem => Language.DiademDutyType,
            DutyCategory.HuntTrain => Language.TheHunt,
            DutyCategory.Fate => Language.Fates,
            DutyCategory.ZoneVisit => Language.InPassing,
            DutyCategory.Interaction => Language.Interactions,
            DutyCategory.Crucible => Language.CrucibleOfTheUnbroken,
            _ => Language.OtherDutyType,
        };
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

        if (encounter.IsZoneVisit || Sheets.TerritoryLookup.GetValueOrDefault(encounter.TerritoryTypeId)?.LocationType == LocationType.Overworld)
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
        var contentType = IconContentType(category);
        var iconId = contentType == null ? 0 : DefaultTagCatalog.DutyTypeIcon(contentType.Value);
        return iconId == 0 ? default : new TagIconChoice(TagIconType.Game, iconId);
    }

    private static uint? IconContentType(DutyCategory category)
    {
        return category switch
        {
            DutyCategory.Dungeon => DungeonsType,
            DutyCategory.Guildhest => GuildhestsType,
            DutyCategory.Trial or DutyCategory.ExtremeTrial or DutyCategory.UnrealTrial => TrialsType,
            DutyCategory.NormalRaid or DutyCategory.FierceRaid or DutyCategory.SavageRaid or DutyCategory.AllianceRaid or DutyCategory.ChaoticAllianceRaid => RaidsType,
            DutyCategory.UltimateRaid => UltimateRaidsType,
            DutyCategory.DeepDungeon => DeepDungeonsType,
            DutyCategory.VariantCriterion => VariantCriterionType,
            DutyCategory.TreasureDungeon => TreasureHuntType,
            DutyCategory.FieldOperation or DutyCategory.FieldOperationRaid => EurekaType,
            DutyCategory.PvP => PvPType,
            DutyCategory.GoldSaucer => GoldSaucerType,
            DutyCategory.OceanFishing => OceanFishingType,
            DutyCategory.Diadem => DisciplesOfTheLandType,
            DutyCategory.Crucible => CrucibleType,
            _ => null,
        };
    }

    public static bool AllowsFirstToLeave(uint territory_id)
    {
        // Everyone is thrown out of a treasure dungeon together, so nobody leaves first.
        return AllowsMarkers(territory_id) && Of(territory_id) != DutyCategory.TreasureDungeon;
    }

    public static bool AllowsMarkers(uint territory_id) => !TypesWithoutMarkers.Contains(Of(territory_id));

    public static bool IsFieldOpVisit(uint territory_id) => Of(territory_id) == DutyCategory.FieldOperation;

    public static bool IsFieldOp(uint territory_id)
    {
        var category = Of(territory_id);
        return category == DutyCategory.FieldOperation || category == DutyCategory.FieldOperationRaid;
    }

    public static bool HasSpecificDuties(DutyCategory category) => !TypesWithoutDuties.Contains(category);

    public static (ushort SortKey, uint RowId) FinderOrder(uint territory_id)
    {
        var condition = DefaultTagCatalog.DutyFinderEntry(territory_id);
        return (condition?.SortKey ?? ushort.MaxValue, condition?.RowId ?? uint.MaxValue);
    }

    public static bool HasDeaths(DutyCategory category)
    {
        return category != DutyCategory.GoldSaucer && category != DutyCategory.OceanFishing;
    }

    public static bool IsKeyboundBrawler(uint territory_id) => territory_id == KeyboundBrawlerId;

    public static bool HasClears(uint territory_id)
    {
        var category = Of(territory_id);
        return IsKeyboundBrawler(territory_id) || HasClears(category) || (category == DutyCategory.Other && IsNewType(territory_id));
    }

    public static bool HasClears(DutyCategory category) => !TypesWithoutClears.Contains(category);

    // A kind of duty the game added that HWM has no duty type for yet. Its clears are saved, so none are lost before it gets one.
    public static bool IsNewType(uint territory_id)
    {
        var condition = DefaultTagCatalog.DutyFinderEntry(territory_id);
        return condition != null && KnownCategory(condition.Value) == null;
    }

    public static DutyCategory Of(uint territory_id)
    {
        var condition = DefaultTagCatalog.DutyFinderEntry(territory_id);
        if (condition == null)
        {
            return DutyCategory.Other;
        }

        // Only field ops let this many parties into one instance, so a whole new one is known by that until its type is added.
        var isNewFieldOp = condition.Value.ContentMemberType.ValueNullable?.PartyCount >= FieldOpPartyCount;
        return KnownCategory(condition.Value) ?? (isNewFieldOp ? DutyCategory.FieldOperation : DutyCategory.Other);
    }

    private static DutyCategory? KnownCategory(ContentFinderCondition duty)
    {
        var dutyName = duty.Name.ExtractText();
        if (FieldOperationRaidNames.Contains(dutyName))
        {
            return DutyCategory.FieldOperationRaid;
        }

        return duty.ContentType.RowId switch
        {
            DungeonsType => DutyCategory.Dungeon,
            GuildhestsType => DutyCategory.Guildhest,
            TrialsType => TrialCategory(dutyName, duty.HighEndDuty),
            FinalVerseType => DutyCategory.Trial,
            RaidsType => RaidCategory(dutyName, duty),
            PvPType => DutyCategory.PvP,
            GoldSaucerType => DutyCategory.GoldSaucer,
            DisciplesOfTheLandType => GatheringCategory(duty),
            LegacyDiademType => DutyCategory.Diadem,
            ChaoticAllianceRaidType => DutyCategory.ChaoticAllianceRaid,
            TreasureHuntType => DutyCategory.TreasureDungeon,
            DeepDungeonsType => DutyCategory.DeepDungeon,
            UltimateRaidsType => DutyCategory.UltimateRaid,
            VariantCriterionType => DutyCategory.VariantCriterion,
            CrucibleType => DutyCategory.Crucible,
            EurekaType or BozjaType or OccultCrescentType => DutyCategory.FieldOperation,
            _ => TypesLeftAsOther.Contains(duty.ContentType.RowId) ? DutyCategory.Other : null,
        };
    }

    private static DutyCategory TrialCategory(string duty_name, bool is_high_end)
    {
        if (HasTag(duty_name, UnrealTag))
        {
            return DutyCategory.UnrealTrial;
        }

        return is_high_end || HasTag(duty_name, ExtremeTag) ? DutyCategory.ExtremeTrial : DutyCategory.Trial;
    }

    private static DutyCategory RaidCategory(string duty_name, ContentFinderCondition condition)
    {
        if (condition.ContentMemberType.ValueNullable?.PartyCount >= AlliancePartyCount)
        {
            return condition.HighEndDuty || HasTag(duty_name, ChaoticTag) ? DutyCategory.ChaoticAllianceRaid : DutyCategory.AllianceRaid;
        }

        if (HasTag(duty_name, FierceTag))
        {
            return DutyCategory.FierceRaid;
        }

        return condition.HighEndDuty || HasTag(duty_name, SavageTag) ? DutyCategory.SavageRaid : DutyCategory.NormalRaid;
    }

    private static DutyCategory? GatheringCategory(ContentFinderCondition condition)
    {
        return condition.TerritoryType.ValueNullable?.TerritoryIntendedUse.RowId switch
        {
            OceanFishingUse => DutyCategory.OceanFishing,
            DiademUse => DutyCategory.Diadem,
            _ => null,
        };
    }

    private static bool HasTag(string duty_name, string tag) => duty_name.Contains(tag, StringComparison.OrdinalIgnoreCase);

    #endregion
}
