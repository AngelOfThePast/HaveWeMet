using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Dalamud.Interface;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static class DefaultTagCatalog
{
    #region Fields

    private const uint JobIconBase = 62100;
    private const byte TankRole = 1;
    private const byte HealerRole = 4;
    public const uint HuntDutyTypeId = 1000;
    public const uint FateDutyTypeId = 1001;
    private const uint UnknownDutyTypeOrder = uint.MaxValue;
    private const uint FieldOpUiColor = 546;
    private const uint VariantCriterionUiColor = 538;
    private const uint PvpDutyUiColor = 539;
    private const uint TankUiColor = 513;
    private const uint HealerUiColor = 761;
    private const uint DamageUiColor = 18;
    private const uint CrafterGathererUiColor = 4;
    private const uint EurekaContentType = 26;
    private const uint BozjaContentType = 29;
    private const uint OccultCrescentContentType = 38;
    private const uint DungeonsContentType = 2;
    private const uint TrialsContentType = 4;
    private const uint RaidsContentType = 5;
    private const uint GoldSaucerContentType = 19;
    private const uint DeepDungeonsContentType = 21;
    private const uint FinalVerseContentType = 39;
    private const uint CrucibleContentType = 40;
    private const uint TownUse = 0;
    private const uint FieldUse = 1;
    private const uint HousingWardUse = 13;
    private const uint FirmamentUse = 21;
    private const uint FirmamentUiColor = 512;
    private const uint GoldSaucerUse = 23;
    private const uint KeyboundSquareId = 1360;
    private const uint InstanceLobbyUse = 12;
    private const uint GangosId = 915;
    private const uint PhantomVillageId = 1278;
    private const uint CosmicExplorationUse = 60;
    private const uint CosmicExplorationIcon = 61852;
    private const uint CosmicExplorationUiColor = 1;

    #endregion

    #region Properties

    private static Dictionary<uint, uint> DutyTypeUiColors { get; } = new()
    {
        [GoldSaucerContentType] = 40,
        [CrucibleContentType] = 59,
        [DungeonsContentType] = 517,
        [TrialsContentType] = 511,
        [RaidsContentType] = 752,
        [DeepDungeonsContentType] = 543,
    };

    private static Vector4 HighEndDutyColor { get; } = new(0.65f, 0.35f, 0.85f, 1f);
    private static Vector4 DutyColor { get; } = new(0.3f, 0.6f, 0.7f, 1f);
    private static Vector4 SoupColor { get; } = new(0.9f, 0.5f, 0.15f, 1f);
    private static Vector4 LeftEarlyColor { get; } = new(0.9f, 0.55f, 0.2f, 1f);
    private static Vector4 ToxicColor { get; } = new(0.25f, 0f, 0.5f, 1f);
    private static Vector4 FirstToLeaveColor { get; } = new(0.85f, 0.25f, 0.25f, 1f);
    private static Vector4 FloorWipeColor { get; } = new(0.75f, 0.2f, 0.2f, 1f);
    private static Vector4 RunOngoingColor { get; } = new(0.3f, 0.6f, 0.95f, 1f);
    private static Vector4 RunClearedColor { get; } = new(0.3f, 0.8f, 0.4f, 1f);
    private static Vector4 TeamAwardColor { get; } = new(0.3f, 0.6f, 0.95f, 1f);
    private static Vector4 MatchAwardColor { get; } = new(0.95f, 0.75f, 0.2f, 1f);
    private static Vector4 LegendColor { get; } = new(0.85f, 0.35f, 0.9f, 1f);
    private static Vector4 GodColor { get; } = new(0.95f, 0.3f, 0.3f, 1f);
    private static Vector4 PhantomJobColor { get; } = new(0.55f, 0.4f, 0.85f, 1f);
    private static Vector4 RunAbandonedColor { get; } = new(0.55f, 0.55f, 0.6f, 1f);
    private static Vector4 AreaColor { get; } = new(0.4f, 0.55f, 0.45f, 1f);
    private static HashSet<uint> AreaUses { get; } = [TownUse, FieldUse, HousingWardUse, FirmamentUse, GoldSaucerUse, CosmicExplorationUse];

    #endregion

    #region Answers

    public static IEnumerable<uint> JobIcons()
    {
        return Jobs().Select(t => t.IconId);
    }

    public static IEnumerable<Tag> Jobs()
    {
        return Sheets.JobLookup.Keys.Select(Job)
                                    .OfType<Tag>();
    }

    public static IEnumerable<uint> DutyTypeIcons()
    {
        return Plugin.DataManager.GetExcelSheet<ContentType>().Select(c => c.Icon)
                                                              .Where(i => i != 0)
                                                              .Distinct()
                                                              .Order();
    }

    public static uint? DutyTypeId(uint territory_id)
    {
        var order = DutyType(territory_id).Order;
        return order == UnknownDutyTypeOrder ? null : order;
    }

    public static string DutyTypeName(uint duty_type_id)
    {
        return duty_type_id switch
        {
            HuntDutyTypeId => Language.TheHunt,
            FateDutyTypeId => Language.Fates,
            _ => ContentTypeName(duty_type_id) ?? Language.OtherDuties,
        };
    }

    public static Tag? Create(TagType type, uint game_id)
    {
        return type switch
        {
            TagType.Job => Job(game_id),
            TagType.Duty => Duty(game_id),
            TagType.Marker => Marker((EncounterMarker)game_id),
            TagType.CriticalEngagement => CriticalEngagement(game_id),
            TagType.NotoriousMonster => NotoriousMonster(game_id),
            TagType.PhantomJob => PhantomJob(game_id),
            TagType.Area => Area(game_id),
            _ => null,
        };
    }

    public static Tag? Job(uint job_id)
    {
        if (job_id == 0 || !Sheets.JobLookup.TryGetValue(job_id, out var foundJob) || string.IsNullOrWhiteSpace(foundJob.Code))
        {
            return null;
        }

        return new Tag
        {
            Type = TagType.Job,
            IsDefault = true,
            GameId = job_id,
            Name = foundJob.Code,
            Description = CultureInfo.CurrentCulture.TextInfo.ToTitleCase(foundJob.Name),
            IconType = TagIconType.Game,
            IconId = JobIconBase + job_id,
            Color = RoleUiColor(job_id),
        };
    }

    private static uint RoleUiColor(uint job_id)
    {
        var role = Sheets.ClassJobSheet.GetRowOrDefault(job_id)?.Role ?? 0;
        return role switch
        {
            TankRole => TankUiColor,
            HealerRole => HealerUiColor,
            0 => CrafterGathererUiColor,
            _ => DamageUiColor,
        };
    }

    public static Tag? CriticalEngagement(uint dynamic_event_id)
    {
        if (dynamic_event_id == FieldOpRaids.BaldesionArsenalId)
        {
            return FieldOpEventTag(TagType.CriticalEngagement, dynamic_event_id, FieldOpRaids.Name(dynamic_event_id), Language.FieldOpRaid, DutyTypeIcon(EurekaContentType));
        }

        var engagement = Plugin.DataManager.GetExcelSheet<DynamicEvent>().GetRowOrDefault(dynamic_event_id);
        var isRaid = engagement?.EventType.RowId == FieldOpRaids.RaidEventType;
        var iconId = isRaid && FieldOpRaids.IsForkedTower(dynamic_event_id) ? DutyTypeIcon(OccultCrescentContentType) : engagement?.EventType.ValueNullable?.IconObjective0 ?? 0;
        return FieldOpEventTag(TagType.CriticalEngagement, dynamic_event_id, engagement?.Name.ExtractText(), isRaid ? Language.FieldOpRaid : Language.CriticalEngagementEvent, iconId);
    }

    public static Tag? PhantomJob(uint phantom_job_id)
    {
        var job = PhantomJobs.Get(phantom_job_id);
        if (job == null)
        {
            return null;
        }

        return new Tag
        {
            Type = TagType.PhantomJob,
            IsDefault = true,
            GameId = phantom_job_id,
            Name = PhantomJobs.Code(phantom_job_id),
            Description = job.Name,
            IconType = TagIconType.Game,
            IconId = job.IconId,
            Color = Sheets.FindClosestTextColor(PhantomJobColor).Id,
        };
    }

    public static Tag? NotoriousMonster(uint fate_id)
    {
        var monsterTag = FieldOpEventTag(TagType.NotoriousMonster, fate_id, NotoriousMonsters.Name(fate_id), Language.NotoriousMonsterEvent, DutyTypeIcon(EurekaContentType));
        if (monsterTag != null)
        {
            monsterTag.Description = string.Format(Language.TagDescription, Language.NotoriousMonsterEvent, NotoriousMonsters.FateName(fate_id));
        }

        return monsterTag;
    }

    private static Tag? FieldOpEventTag(TagType type, uint game_id, string? event_name, string type_name, uint icon_id)
    {
        if (string.IsNullOrWhiteSpace(event_name))
        {
            return null;
        }

        return new Tag
        {
            Type = type,
            IsDefault = true,
            GameId = game_id,
            Name = event_name,
            Description = string.Format(Language.TagDescription, type_name, event_name),
            IconType = icon_id == 0 ? TagIconType.None : TagIconType.Game,
            IconId = icon_id,
            Color = FieldOpUiColor,
        };
    }

    public static IEnumerable<Tag> Markers()
    {
        return Enum.GetValues<EncounterMarker>().Select(Marker)
                                                .OfType<Tag>();
    }

    public static ContentFinderCondition? DutyFinderEntry(uint territory_id)
    {
        var contentId = Sheets.TerritoryLookup.TryGetValue(territory_id, out var foundTerritory) ? foundTerritory.ContentId : 0;
        return Sheets.ContentFinderSheet.GetRowOrDefault(contentId);
    }

    public static (uint Order, string Name) DutyType(uint territory_id)
    {
        var contentTypeId = DutyFinderEntry(territory_id)?.ContentType.RowId ?? 0;
        var dutyTypeId = contentTypeId == FinalVerseContentType ? TrialsContentType : contentTypeId;
        var typeName = ContentTypeName(dutyTypeId);
        return string.IsNullOrWhiteSpace(typeName) ? (UnknownDutyTypeOrder, Language.OtherDuties) : (dutyTypeId, typeName);
    }

    private static string? ContentTypeName(uint duty_type_id)
    {
        return duty_type_id == CrucibleContentType ? Language.CrucibleOfTheUnbroken : Plugin.DataManager.GetExcelSheet<ContentType>().GetRowOrDefault(duty_type_id)?.Name.ExtractText();
    }

    public static uint DutyTypeIcon(uint duty_type_id)
    {
        return duty_type_id switch
        {
            HuntDutyTypeId => HuntTrainLabel.HuntIconId,
            FateDutyTypeId => DutyCategories.FateIconId,
            _ => Plugin.DataManager.GetExcelSheet<ContentType>().GetRowOrDefault(duty_type_id)?.Icon ?? 0,
        };
    }

    public static Tag? Marker(EncounterMarker marker)
    {
        return marker switch
        {
            EncounterMarker.LeftEarly => MarkerTag(marker, Language.LeftEarlyMarker, Language.LeftEarlyMarkerDescription, FontAwesomeIcon.DoorOpen, LeftEarlyColor),
            EncounterMarker.FirstTimeClear => MarkerTag(marker, Language.FirstTimeClearMarker, Language.FirstTimeClearMarkerDescription, FontAwesomeIcon.Trophy, RunClearedColor),
            EncounterMarker.Toxic => MarkerTag(marker, Language.ToxicMarker, Language.ToxicMarkerDescription, FontAwesomeIcon.Biohazard, ToxicColor),
            EncounterMarker.StarPlayer => MarkerTag(marker, Language.StarPlayerMarker, Language.StarPlayerMarkerDescription, FontAwesomeIcon.Star, MatchAwardColor),
            EncounterMarker.CalloutKing => MarkerTag(marker, Language.CalloutKingMarker, Language.CalloutMarkerDescription, FontAwesomeIcon.ChessKing, LegendColor),
            EncounterMarker.CalloutQueen => MarkerTag(marker, Language.CalloutQueenMarker, Language.CalloutMarkerDescription, FontAwesomeIcon.ChessQueen, LegendColor),
            EncounterMarker.Goat => MarkerTag(marker, Language.GoatMarker, Language.GoatMarkerDescription, FontAwesomeIcon.Medal, MatchAwardColor),
            EncounterMarker.FirstToLeave => MarkerTag(marker, Language.FirstToLeaveMarker, Language.FirstToLeaveMarkerDescription, FontAwesomeIcon.SignOutAlt, FirstToLeaveColor),
            EncounterMarker.FloorWipe => MarkerTag(marker, Language.FloorWipeMarker, Language.FloorWipeMarkerDescription, FontAwesomeIcon.Skull, FloorWipeColor),
            EncounterMarker.RunOngoing => MarkerTag(marker, Language.RunOngoingMarker, Language.RunOngoingMarkerDescription, FontAwesomeIcon.HourglassHalf, RunOngoingColor),
            EncounterMarker.RunCleared => MarkerTag(marker, Language.RunClearedMarker, Language.RunClearedMarkerDescription, FontAwesomeIcon.Check, RunClearedColor),
            EncounterMarker.RunAbandoned => MarkerTag(marker, Language.RunAbandonedMarker, Language.RunAbandonedMarkerDescription, FontAwesomeIcon.Ban, RunAbandonedColor),
            EncounterMarker.Mvp => MarkerTag(marker, Language.MvpMarker, Language.MvpMarkerDescription, FontAwesomeIcon.Star, TeamAwardColor),
            EncounterMarker.MatchMvp => MarkerTag(marker, Language.MatchMvpMarker, Language.MatchMvpMarkerDescription, FontAwesomeIcon.Crown, MatchAwardColor),
            EncounterMarker.PvpLegend => MarkerTag(marker, Language.PvpLegendMarker, Language.PvpLegendMarkerDescription, FontAwesomeIcon.Trophy, LegendColor),
            EncounterMarker.PvpGod => MarkerTag(marker, Language.PvpGodMarker, Language.PvpGodMarkerDescription, FontAwesomeIcon.Bolt, GodColor),
            EncounterMarker.BattleMedic => MarkerTag(marker, Language.BattleMedicMarker, Language.BattleMedicMarkerDescription, FontAwesomeIcon.Medkit, TeamAwardColor),
            EncounterMarker.TopBattleMedic => MarkerTag(marker, Language.TopBattleMedicMarker, Language.TopBattleMedicMarkerDescription, FontAwesomeIcon.Heartbeat, MatchAwardColor),
            EncounterMarker.GuardianAngel => MarkerTag(marker, Language.GuardianAngelMarker, Language.GuardianAngelMarkerDescription, FontAwesomeIcon.Dove, LegendColor),
            EncounterMarker.Sturdy => MarkerTag(marker, Language.SturdyMarker, Language.SturdyMarkerDescription, FontAwesomeIcon.ShieldAlt, TeamAwardColor),
            EncounterMarker.Invincible => MarkerTag(marker, Language.InvincibleMarker, Language.InvincibleMarkerDescription, FontAwesomeIcon.Shield, MatchAwardColor),
            EncounterMarker.Immortal => MarkerTag(marker, Language.ImmortalMarker, Language.ImmortalMarkerDescription, FontAwesomeIcon.Cross, LegendColor),
            EncounterMarker.Killer => MarkerTag(marker, Language.KillerMarker, Language.KillerMarkerDescription, FontAwesomeIcon.Crosshairs, TeamAwardColor),
            EncounterMarker.TopKiller => MarkerTag(marker, Language.TopKillerMarker, Language.TopKillerMarkerDescription, FontAwesomeIcon.FistRaised, MatchAwardColor),
            EncounterMarker.Assistant => MarkerTag(marker, Language.AssistantMarker, Language.AssistantMarkerDescription, FontAwesomeIcon.HandsHelping, TeamAwardColor),
            EncounterMarker.TopAssistant => MarkerTag(marker, Language.TopAssistantMarker, Language.TopAssistantMarkerDescription, FontAwesomeIcon.Handshake, MatchAwardColor),
            EncounterMarker.ObjectiveLeader => MarkerTag(marker, Language.ObjectiveLeaderMarker, Language.ObjectiveLeaderMarkerDescription, FontAwesomeIcon.Flag, TeamAwardColor),
            EncounterMarker.Soup => MarkerTag(marker, Language.SoupMarker, Language.SoupMarkerDescription, FontAwesomeIcon.MugHot, SoupColor),
            EncounterMarker.CoConductor => MarkerTag(marker, Language.CoConductorMarker, Language.CoConductorMarkerDescription, FontAwesomeIcon.Bullhorn, TeamAwardColor),
            EncounterMarker.Conductor => MarkerTag(marker, Language.ConductorMarker, Language.ConductorMarkerDescription, FontAwesomeIcon.Bullhorn, TeamAwardColor),
            EncounterMarker.RaidLead => MarkerTag(marker, Language.RaidLeadMarker, Language.RaidLeadMarkerDescription, FontAwesomeIcon.Crown, MatchAwardColor),
            EncounterMarker.ShotCaller => MarkerTag(marker, Language.ShotCallerMarker, Language.ShotCallerMarkerDescription, FontAwesomeIcon.Headset, TeamAwardColor),
            EncounterMarker.TerribleShotCaller => MarkerTag(marker, Language.TerribleShotCallerMarker, Language.TerribleShotCallerMarkerDescription, FontAwesomeIcon.CommentSlash, FirstToLeaveColor),
            EncounterMarker.PreviousRaidLead => MarkerTag(marker, Language.PreviousRaidLeadMarker, Language.PreviousRaidLeadMarkerDescription, FontAwesomeIcon.Crown, MatchAwardColor),
            EncounterMarker.PreviousShotCaller => MarkerTag(marker, Language.PreviousShotCallerMarker, Language.PreviousShotCallerMarkerDescription, FontAwesomeIcon.Headset, TeamAwardColor),
            EncounterMarker.PreviousTerribleShotCaller => MarkerTag(marker, Language.PreviousTerribleShotCallerMarker, Language.PreviousTerribleShotCallerMarkerDescription, FontAwesomeIcon.CommentSlash, FirstToLeaveColor),
            _ => null,
        };
    }

    private static Tag MarkerTag(EncounterMarker marker, string marker_name, string description, FontAwesomeIcon icon, Vector4 color)
    {
        return new()
        {
            Type = TagType.Marker,
            IsDefault = true,
            GameId = (uint)marker,
            Name = marker_name,
            Description = description,
            IconType = TagIconType.FontAwesome,
            IconId = (uint)icon,
            Color = Sheets.FindClosestTextColor(color).Id,
        };
    }

    public static Tag? Area(uint territory_id)
    {
        var area = Plugin.DataManager.GetExcelSheet<TerritoryType>().GetRowOrDefault(territory_id);
        var areaName = area?.PlaceName.ValueNullable?.Name.ExtractText();
        if (area == null || string.IsNullOrWhiteSpace(areaName) || !HasAreaTag(area.Value))
        {
            return null;
        }

        var region = area.Value.PlaceNameRegion.ValueNullable?.Name.ExtractText();
        var (iconType, iconId, colorId) = AreaIcon(area.Value);
        return new Tag
        {
            Type = TagType.Area,
            IsDefault = true,
            GameId = territory_id,
            Name = areaName,
            Description = string.IsNullOrEmpty(region) ? areaName : string.Format(Language.TagDescription, region, areaName),
            IconType = iconType,
            IconId = iconId,
            Color = colorId,
        };
    }

    private static bool HasAreaTag(TerritoryType area)
    {
        var use = area.TerritoryIntendedUse.RowId;
        return use != InstanceLobbyUse && (AreaUses.Contains(use) || !LocationTypeExtensions.IsDutyTerritory(area.RowId));
    }

    private static (TagIconType Type, uint IconId, uint ColorId) AreaIcon(TerritoryType area)
    {
        var use = area.TerritoryIntendedUse.RowId;
        if (use == GoldSaucerUse || area.RowId == KeyboundSquareId)
        {
            return (TagIconType.Game, DutyTypeIcon(GoldSaucerContentType), DutyTypeUiColors[GoldSaucerContentType]);
        }

        if (use == CosmicExplorationUse)
        {
            return (TagIconType.Game, CosmicExplorationIcon, CosmicExplorationUiColor);
        }

        if (area.RowId == GangosId || area.RowId == PhantomVillageId)
        {
            return (TagIconType.Game, DutyTypeIcon(area.RowId == GangosId ? BozjaContentType : OccultCrescentContentType), FieldOpUiColor);
        }

        return AreaEmblem(area);
    }

    private static (TagIconType Type, uint IconId, uint ColorId) AreaEmblem(TerritoryType area)
    {
        var areaEmblem = RegionEmblems.OfArea(area.RowId);
        var emblem = areaEmblem ?? RegionEmblems.Of(area.PlaceNameRegion.RowId);
        var colorId = area.TerritoryIntendedUse.RowId == FirmamentUse ? FirmamentUiColor : Sheets.FindClosestTextColor(emblem?.Color ?? AreaColor).Id;
        if (areaEmblem != null)
        {
            return (TagIconType.Area, area.RowId, colorId);
        }

        return (emblem == null ? TagIconType.None : TagIconType.Region, area.PlaceNameRegion.RowId, colorId);
    }

    public static Tag? Duty(uint territory_id)
    {
        if (!Sheets.TerritoryLookup.TryGetValue(territory_id, out var dutyTerritory) || !dutyTerritory.InContent())
        {
            return null;
        }

        var dutyName = CapitalizeFirst(dutyTerritory.ContentName);
        var iconId = Sheets.ContentFinderSheet.GetRowOrDefault(dutyTerritory.ContentId)?.ContentType.ValueNullable?.Icon ?? 0;
        return new Tag
        {
            Type = TagType.Duty,
            IsDefault = true,
            GameId = territory_id,
            Name = DutyTagName(territory_id, dutyName),
            Description = DutyDescription(dutyTerritory, dutyName),
            IconType = iconId == 0 ? TagIconType.None : TagIconType.Game,
            IconId = iconId,
            Color = DutyUiColor(dutyTerritory),
        };
    }

    private static uint DutyUiColor(Territory duty_territory)
    {
        var isHighEnd = duty_territory.LocationType == LocationType.HighEndContent;
        return DutyCategories.Of(duty_territory.TerritoryId) switch
        {
            DutyCategory.PvP => PvpDutyUiColor,
            DutyCategory.FieldOperation => FieldOpUiColor,
            DutyCategory.FieldOperationRaid => FieldOpUiColor,
            DutyCategory.VariantCriterion => VariantCriterionUiColor,
            _ => isHighEnd ? Sheets.FindClosestTextColor(HighEndDutyColor).Id : DutyTypeUiColor(duty_territory.TerritoryId),
        };
    }

    private static uint DutyTypeUiColor(uint territory_id)
    {
        // The Final Verse is a trial that keeps the deep dungeon look.
        var isFinalVerse = DutyFinderEntry(territory_id)?.ContentType.RowId == FinalVerseContentType;
        return DutyTypeUiColors.TryGetValue(isFinalVerse ? DeepDungeonsContentType : DutyType(territory_id).Order, out var colorId) ? colorId : Sheets.FindClosestTextColor(DutyColor).Id;
    }

    private static string DutyTagName(uint territory_id, string duty_name)
    {
        var category = DutyCategories.Of(territory_id);
        var level = category == DutyCategory.Dungeon || category == DutyCategory.Guildhest ? DutyFinderEntry(territory_id)?.ClassJobLevelRequired ?? 0 : 0;
        return level > 0 ? string.Format(Language.LevelledDuty, level, duty_name) : duty_name;
    }

    private static string DutyDescription(Territory duty_territory, string duty_name)
    {
        var (order, typeName) = DutyType(duty_territory.TerritoryId);
        var dutyType = order == UnknownDutyTypeOrder ? Language.Duty : Singular(typeName);
        var fullType = duty_territory.LocationType == LocationType.HighEndContent ? string.Format(Language.HighEndDutyType, dutyType) : dutyType;
        return string.Format(Language.TagDescription, fullType, duty_name);
    }

    private static string Singular(string plural_name)
    {
        return plural_name.EndsWith('s') && !plural_name.EndsWith("ss", StringComparison.Ordinal) ? plural_name[..^1] : plural_name;
    }

    public static string CapitalizeFirst(string text)
    {
        return string.IsNullOrEmpty(text) ? text : char.ToUpperInvariant(text[0]) + text[1..];
    }

    #endregion
}
