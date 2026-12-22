using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Dalamud.Interface;

namespace HaveWeMet;

public static class DefaultTagCatalog
{
    #region Fields

    private const uint JobIconBase = 62100;
    private const byte TankRole = 1;
    private const byte HealerRole = 4;
    private const string DutyDescriptionFormat = "{0}: {1}";
    private const string HighEndPrefix = "High-end ";
    private const string LevelledDutyNameFormat = "Lvl.{0} - {1}";
    private const string GenericDutyTypeName = "Duty";
    private const string OtherDutiesName = "Other Duties";
    private const string HuntDutyTypeName = "The Hunt";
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
    private const uint CrucibleContentType = 40;
    private const string CriticalEngagementName = "Critical engagement";
    private const string FieldOpRaidName = "Field op raid";
    private const string NotoriousMonsterName = "Notorious monster";
    private const string CrucibleName = "Crucible of the Unbroken";
    private const string CalloutDescription = "This person calls people out on mechanics, whether justified or not.";
    private static readonly Dictionary<uint, string> DutyTypeNames = new()
    {
        [CrucibleContentType] = CrucibleName,
    };
    private static readonly Dictionary<uint, uint> DutyTypeUiColors = new()
    {
        [GoldSaucerContentType] = 40,
        [CrucibleContentType] = 59,
        [DungeonsContentType] = 517,
        [TrialsContentType] = 511,
        [RaidsContentType] = 752,
        [DeepDungeonsContentType] = 543,
    };
    private static readonly Vector4 HighEndDutyColor = new(0.65f, 0.35f, 0.85f, 1f);
    private static readonly Vector4 DutyColor = new(0.3f, 0.6f, 0.7f, 1f);
    private static readonly Vector4 SoupColor = new(0.9f, 0.5f, 0.15f, 1f);
    private static readonly Vector4 LeftEarlyColor = new(0.9f, 0.55f, 0.2f, 1f);
    private static readonly Vector4 ToxicColor = new(0.25f, 0f, 0.5f, 1f);
    private static readonly Vector4 FirstToLeaveColor = new(0.85f, 0.25f, 0.25f, 1f);
    private static readonly Vector4 FloorWipeColor = new(0.75f, 0.2f, 0.2f, 1f);
    private static readonly Vector4 RunOngoingColor = new(0.3f, 0.6f, 0.95f, 1f);
    private static readonly Vector4 RunClearedColor = new(0.3f, 0.8f, 0.4f, 1f);
    private static readonly Vector4 TeamAwardColor = new(0.3f, 0.6f, 0.95f, 1f);
    private static readonly Vector4 MatchAwardColor = new(0.95f, 0.75f, 0.2f, 1f);
    private static readonly Vector4 LegendColor = new(0.85f, 0.35f, 0.9f, 1f);
    private static readonly Vector4 GodColor = new(0.95f, 0.3f, 0.3f, 1f);
    private static readonly Vector4 PhantomJobColor = new(0.55f, 0.4f, 0.85f, 1f);
    private static readonly Vector4 RunAbandonedColor = new(0.55f, 0.55f, 0.6f, 1f);
    private static readonly Vector4 AreaColor = new(0.4f, 0.55f, 0.45f, 1f);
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
    private static readonly HashSet<uint> AreaUses = [TownUse, FieldUse, HousingWardUse, FirmamentUse, GoldSaucerUse, CosmicExplorationUse];

    #endregion

    #region Methods

    public static IEnumerable<Tag> Jobs()
    {
        return Sheets.JobLookup.Keys.Select(Job)
                                    .OfType<Tag>();
    }

    public static IEnumerable<uint> JobIcons()
    {
        return Jobs().Select(t => t.IconId);
    }

    public static IEnumerable<uint> DutyTypeIcons()
    {
        return Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.ContentType>()
            .Select(c => c.Icon)
            .Where(i => i != 0)
            .Distinct()
            .Order();
    }

    public static Lumina.Excel.Sheets.ContentFinderCondition? ContentFinderCondition(uint territory_id)
    {
        var contentId = Sheets.TerritoryLookup.TryGetValue(territory_id, out var foundTerritory) ? foundTerritory.ContentId : 0;
        return Sheets.ContentFinderSheet.GetRowOrDefault(contentId);
    }

    public static (uint Order, string Name) DutyType(uint territory_id)
    {
        var dutyContentType = ContentFinderCondition(territory_id)?.ContentType.ValueNullable;
        var typeName = dutyContentType is { } type ? NameOf(type) : string.Empty;
        return string.IsNullOrWhiteSpace(typeName) ? (UnknownDutyTypeOrder, OtherDutiesName) : (dutyContentType!.Value.RowId, typeName);
    }

    public static uint? DutyTypeId(uint territory_id)
    {
        var (order, _) = DutyType(territory_id);
        return order == UnknownDutyTypeOrder ? null : order;
    }

    public static string DutyTypeName(uint duty_type_id)
    {
        return duty_type_id == HuntDutyTypeId ? HuntDutyTypeName :
        duty_type_id == FateDutyTypeId ? HaveWeMet.FateLabel.AllName :
        Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.ContentType>().GetRowOrDefault(duty_type_id) is { } type ? NameOf(type) : OtherDutiesName;
    }

    private static string NameOf(Lumina.Excel.Sheets.ContentType type)
    {
        return DutyTypeNames.GetValueOrDefault(type.RowId) ?? type.Name.ExtractText();
    }

    public static uint DutyTypeIcon(uint duty_type_id)
    {
        return duty_type_id == HuntDutyTypeId ? HaveWeMet.HuntTrainLabel.HuntIconId :
        duty_type_id == FateDutyTypeId ? DutyCategories.FateIconId :
        Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.ContentType>().GetRowOrDefault(duty_type_id)?.Icon ?? 0;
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

    public static Tag? CriticalEngagement(uint dynamic_event_id)
    {
        if (dynamic_event_id == FieldOpRaids.BaldesionArsenalId)
        {
            return FieldOpEventTag(TagType.CriticalEngagement, dynamic_event_id, FieldOpRaids.Name(dynamic_event_id), FieldOpRaidName, DutyTypeIcon(EurekaContentType));
        }

        if (Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.DynamicEvent>().GetRowOrDefault(dynamic_event_id) is not { } engagement)
        {
            return null;
        }

        var isRaid = engagement.EventType.RowId == FieldOpRaids.RaidEventType;
        var iconId = isRaid &&
                     FieldOpRaids.IsForkedTower(dynamic_event_id) ? DutyTypeIcon(OccultCrescentContentType) : engagement.EventType.ValueNullable?.IconObjective0 ?? 0;
        return FieldOpEventTag(TagType.CriticalEngagement, dynamic_event_id, engagement.Name.ExtractText(), isRaid ? FieldOpRaidName : CriticalEngagementName, iconId);
    }

    public static Tag? PhantomJob(uint phantom_job_id)
    {
        if (PhantomJobs.Get(phantom_job_id) is not { } job)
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
        var monsterTag = FieldOpEventTag(TagType.NotoriousMonster, fate_id, NotoriousMonsters.Name(fate_id), NotoriousMonsterName, DutyTypeIcon(EurekaContentType));
        if (monsterTag != null)
        {
            monsterTag.Description = string.Format(DutyDescriptionFormat, NotoriousMonsterName, NotoriousMonsters.FateName(fate_id));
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
            Description = string.Format(DutyDescriptionFormat, type_name, event_name),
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

    public static Tag? Marker(EncounterMarker marker)
    {
        return marker switch
        {
            EncounterMarker.LeftEarly => MarkerTag(marker, "Left early", "Left before the duty was completed.", FontAwesomeIcon.DoorOpen, LeftEarlyColor),
            EncounterMarker.FirstTimeClear => MarkerTag(marker, "First Time Clear", "Cleared this duty for the first time in this run.", FontAwesomeIcon.Trophy, RunClearedColor),
            EncounterMarker.Toxic => MarkerTag(marker, "Toxic", "Was toxic in this run.", FontAwesomeIcon.Biohazard, ToxicColor),
            EncounterMarker.StarPlayer => MarkerTag(marker, "Star Player", "Stood out in this run.", FontAwesomeIcon.Star, MatchAwardColor),
            EncounterMarker.CalloutKing => MarkerTag(marker, "Callout King", CalloutDescription, FontAwesomeIcon.ChessKing, LegendColor),
            EncounterMarker.CalloutQueen => MarkerTag(marker, "Callout Queen", CalloutDescription, FontAwesomeIcon.ChessQueen, LegendColor),
            EncounterMarker.Goat => MarkerTag(marker, "The G.O.A.T.", "Awarded to a person who you think is one of The Greatest of All Time in this duty.", FontAwesomeIcon.Medal, MatchAwardColor),
            EncounterMarker.FirstToLeave => MarkerTag(marker, "First to leave", "First to leave a duty that was never completed.", FontAwesomeIcon.SignOutAlt, FirstToLeaveColor),
            EncounterMarker.FloorWipe => MarkerTag(marker, "Floor wipe", "The party wiped on this floor set.", FontAwesomeIcon.Skull, FloorWipeColor),
            EncounterMarker.RunOngoing => MarkerTag(marker, "Ongoing", "This deep dungeon run can still be continued.", FontAwesomeIcon.HourglassHalf, RunOngoingColor),
            EncounterMarker.RunCleared => MarkerTag(marker, "Completed", "This deep dungeon run reached the top.", FontAwesomeIcon.Check, RunClearedColor),
            EncounterMarker.RunAbandoned => MarkerTag(marker, "Abandoned", "This deep dungeon run's save was deleted.", FontAwesomeIcon.Ban, RunAbandonedColor),
            EncounterMarker.Mvp => MarkerTag(marker, "Team MVP", "Best (kills + assists) / deaths on their team.", FontAwesomeIcon.Star, TeamAwardColor),
            EncounterMarker.MatchMvp => MarkerTag(marker, "Match MVP", "Best (kills + assists) / deaths in the match.", FontAwesomeIcon.Crown, MatchAwardColor),
            EncounterMarker.PvpLegend => MarkerTag(marker, "PvP Legend", "Match MVP without dying.", FontAwesomeIcon.Trophy, LegendColor),
            EncounterMarker.PvpGod => MarkerTag(marker, "PvP God", "Most kills + assists in the match without dying.", FontAwesomeIcon.Bolt, GodColor),
            EncounterMarker.BattleMedic => MarkerTag(marker, "Battle Medic", "Most HP restored on their team.", FontAwesomeIcon.Medkit, TeamAwardColor),
            EncounterMarker.TopBattleMedic => MarkerTag(marker, "Top Battle Medic", "Most HP restored in the match.", FontAwesomeIcon.Heartbeat, MatchAwardColor),
            EncounterMarker.GuardianAngel => MarkerTag(marker, "Guardian Angel", "Most HP restored in the match without dying.", FontAwesomeIcon.Dove, LegendColor),
            EncounterMarker.Sturdy => MarkerTag(marker, "Sturdy", "Most damage taken per death on their team.", FontAwesomeIcon.ShieldAlt, TeamAwardColor),
            EncounterMarker.Invincible => MarkerTag(marker, "Invincible", "Most damage taken per death in the match.", FontAwesomeIcon.Shield, MatchAwardColor),
            EncounterMarker.Immortal => MarkerTag(marker, "Immortal", "Most damage taken on their team without dying.", FontAwesomeIcon.Cross, LegendColor),
            EncounterMarker.Killer => MarkerTag(marker, "Killer", "Most kills on their team.", FontAwesomeIcon.Crosshairs, TeamAwardColor),
            EncounterMarker.TopKiller => MarkerTag(marker, "Top Killer", "Most kills in the match.", FontAwesomeIcon.FistRaised, MatchAwardColor),
            EncounterMarker.Assistant => MarkerTag(marker, "Assistant", "Most assists on their team.", FontAwesomeIcon.HandsHelping, TeamAwardColor),
            EncounterMarker.TopAssistant => MarkerTag(marker, "Top Assistant", "Most assists in the match.", FontAwesomeIcon.Handshake, MatchAwardColor),
            EncounterMarker.ObjectiveLeader => MarkerTag(marker, "Objective Leader", "Best at the map's objective on their team, such as time on the crystal or occupations.", FontAwesomeIcon.Flag, TeamAwardColor),
            EncounterMarker.Soup => MarkerTag(marker, "Soup", "Joined the Baldesion Arsenal by felling Tristitia, weakening Absolute Virtue.", FontAwesomeIcon.MugHot, SoupColor),
            EncounterMarker.CoConductor => MarkerTag(marker, "Co-conductor", "Shared shouting mark locations with other conductors on this hunt train.", FontAwesomeIcon.Bullhorn, TeamAwardColor),
            EncounterMarker.Conductor => MarkerTag(marker, "Conductor", "Shouted mark locations on this hunt train.", FontAwesomeIcon.Bullhorn, TeamAwardColor),
            EncounterMarker.RaidLead => MarkerTag(marker, "Raid Lead", "Led the raid, calling the strategies and keeping everyone together.", FontAwesomeIcon.Crown, MatchAwardColor),
            EncounterMarker.ShotCaller => MarkerTag(marker, "Shot Caller", "Called the shots for the team in this match.", FontAwesomeIcon.Headset, TeamAwardColor),
            EncounterMarker.TerribleShotCaller => MarkerTag(marker, "Terrible Shot Caller", "Called the shots for the team in this match, and called them badly.", FontAwesomeIcon.CommentSlash, FirstToLeaveColor),
            EncounterMarker.PreviousRaidLead => MarkerTag(marker, "Previous Raid Lead", "Has been a Raid Lead for you in this content before.", FontAwesomeIcon.Crown, MatchAwardColor),
            EncounterMarker.PreviousShotCaller => MarkerTag(marker, "Previous Shot Caller", "Has been a Shot Caller for you in this content before.", FontAwesomeIcon.Headset, TeamAwardColor),
            EncounterMarker.PreviousTerribleShotCaller => MarkerTag(marker, "Previous Terrible Shot Caller", "Has been a Terrible Shot Caller for you in this content before.", FontAwesomeIcon.CommentSlash, FirstToLeaveColor),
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

    public static Tag? Job(uint job_id)
    {
        if (job_id == 0 ||
            !Sheets.JobLookup.TryGetValue(job_id, out var foundJob) ||
            string.IsNullOrWhiteSpace(foundJob.Code))
        {
            return null;
        }

        var fullName = CultureInfo.CurrentCulture.TextInfo.ToTitleCase(foundJob.Name);
        return new Tag
        {
            Type = TagType.Job,
            IsDefault = true,
            GameId = job_id,
            Name = foundJob.Code,
            Description = fullName,
            IconType = TagIconType.Game,
            IconId = JobIconBase + job_id,
            Color = RoleUiColor(job_id),
        };
    }

    public static Tag? Area(uint territory_id)
    {
        if (Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.TerritoryType>().GetRowOrDefault(territory_id) is not { } territory ||
            territory.TerritoryIntendedUse.RowId == InstanceLobbyUse)
        {
            return null;
        }

        if (!AreaUses.Contains(territory.TerritoryIntendedUse.RowId) && LocationTypeExtension.IsDutyTerritory(territory_id))
        {
            return null;
        }

        var areaName = territory.PlaceName.ValueNullable?.Name.ExtractText() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(areaName))
        {
            return null;
        }

        var regionId = territory.PlaceNameRegion.RowId;
        var region = territory.PlaceNameRegion.ValueNullable?.Name.ExtractText() ?? string.Empty;
        var description = string.IsNullOrEmpty(region) ? areaName : string.Format(DutyDescriptionFormat, region, areaName);
        var gameIcon = 0u;
        var gameIconColor = 0u;
        if (territory.TerritoryIntendedUse.RowId == GoldSaucerUse || territory_id == KeyboundSquareId)
        {
            gameIcon = DutyTypeIcon(GoldSaucerContentType);
            gameIconColor = DutyTypeUiColors[GoldSaucerContentType];
        }
        else if (territory_id == GangosId)
        {
            gameIcon = DutyTypeIcon(BozjaContentType);
            gameIconColor = FieldOpUiColor;
        }
        else if (territory_id == PhantomVillageId)
        {
            gameIcon = DutyTypeIcon(OccultCrescentContentType);
            gameIconColor = FieldOpUiColor;
        }
        else if (territory.TerritoryIntendedUse.RowId == CosmicExplorationUse)
        {
            gameIcon = CosmicExplorationIcon;
            gameIconColor = CosmicExplorationUiColor;
        }

        if (gameIcon != 0)
        {
            return new Tag
            {
                Type = TagType.Area,
                IsDefault = true,
                GameId = territory_id,
                Name = areaName,
                Description = description,
                IconType = TagIconType.Game,
                IconId = gameIcon,
                Color = gameIconColor,
            };
        }

        var areaEmblem = RegionEmblems.OfArea(territory_id);
        var emblem = areaEmblem ?? RegionEmblems.Of(regionId);
        return new Tag
        {
            Type = TagType.Area,
            IsDefault = true,
            GameId = territory_id,
            Name = areaName,
            Description = description,
            IconType = areaEmblem != null ? TagIconType.Area : emblem == null ? TagIconType.None : TagIconType.Region,
            IconId = areaEmblem != null ? territory_id : regionId,
            Color = territory.TerritoryIntendedUse.RowId == FirmamentUse ? FirmamentUiColor : Sheets.FindClosestTextColor(emblem?.Color ?? AreaColor).Id,
        };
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
        return DutyCategories.Of(duty_territory.TerritoryId) switch
        {
            DutyCategory.PvP => PvpDutyUiColor,
            DutyCategory.FieldOperation or DutyCategory.FieldOperationRaid => FieldOpUiColor,
            DutyCategory.VariantCriterion => VariantCriterionUiColor,
            _ when duty_territory.LocationType == LocationType.HighEndContent => Sheets.FindClosestTextColor(HighEndDutyColor).Id,
            _ => DutyTypeId(duty_territory.TerritoryId) is { } dutyTypeId &&
                 DutyTypeUiColors.TryGetValue(dutyTypeId, out var color)
                ? color
                : Sheets.FindClosestTextColor(DutyColor).Id,
        };
    }

    private static string DutyTagName(uint territory_id, string duty_name)
    {
        var showsLevel = DutyCategories.Of(territory_id) is DutyCategory.Dungeon or DutyCategory.Guildhest;
        var level = ContentFinderCondition(territory_id)?.ClassJobLevelRequired ?? 0;
        return showsLevel &&
               level > 0 ? string.Format(LevelledDutyNameFormat, level, duty_name) : duty_name;
    }

    private static string DutyDescription(Territory duty_territory, string duty_name)
    {
        var (order, typeName) = DutyType(duty_territory.TerritoryId);
        var type = order == UnknownDutyTypeOrder ? GenericDutyTypeName : Singular(typeName);
        var prefix = duty_territory.LocationType == LocationType.HighEndContent ? HighEndPrefix : string.Empty;
        return string.Format(DutyDescriptionFormat, prefix + type, duty_name);
    }

    private static string Singular(string plural_name)
    {
        return plural_name.EndsWith('s') &&
               !plural_name.EndsWith("ss") ? plural_name[..^1] : plural_name;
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

    public static string CapitalizeFirst(string text)
    {
        return string.IsNullOrEmpty(text) ? text : char.ToUpper(text[0]) + text[1..];
    }

    #endregion
}
