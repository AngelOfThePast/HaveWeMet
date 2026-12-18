using System;
using System.Collections.Generic;
using System.Globalization;
using System.Linq;
using System.Numerics;
using Dalamud.Interface;
using HaveWeMet.Data;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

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
    private const uint CosmicExplorationUse = 60;
    private const uint CosmicExplorationIcon = 61852;
    private const uint CosmicExplorationUiColor = 1;
    private static readonly HashSet<uint> AreaUses = [TownUse, FieldUse, HousingWardUse, FirmamentUse, GoldSaucerUse, CosmicExplorationUse];

    #endregion

    #region Methods

    public static IEnumerable<Tag> Jobs() =>
        Sheets.ClassJobs.Keys.Select(Job).OfType<Tag>();

    public static IEnumerable<uint> JobIcons() =>
        Jobs().Select(tag => tag.IconId);

    public static IEnumerable<uint> DutyTypeIcons() =>
        Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.ContentType>()
            .Select(contentType => contentType.Icon)
            .Where(icon => icon != 0)
            .Distinct()
            .Order();

    public static Lumina.Excel.Sheets.ContentFinderCondition? ContentFinderCondition(uint territoryId)
    {
        var contentId = Sheets.Locations.TryGetValue(territoryId, out var location) ? location.ContentId : 0;
        return Sheets.ContentFinderSheet.GetRowOrDefault(contentId);
    }

    public static (uint Order, string Name) DutyType(uint territoryId)
    {
        var contentType = ContentFinderCondition(territoryId)?.ContentType.ValueNullable;
        var name = contentType is { } type ? NameOf(type) : string.Empty;
        return string.IsNullOrWhiteSpace(name) ? (UnknownDutyTypeOrder, OtherDutiesName) : (contentType!.Value.RowId, name);
    }

    public static uint? DutyTypeId(uint territoryId)
    {
        var (order, _) = DutyType(territoryId);
        return order == UnknownDutyTypeOrder ? null : order;
    }

    public static string DutyTypeName(uint dutyTypeId) =>
        dutyTypeId == HuntDutyTypeId ? HuntDutyTypeName :
        dutyTypeId == FateDutyTypeId ? Windows.Components.FateLabel.AllName :
        Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.ContentType>().GetRowOrDefault(dutyTypeId) is { } type ? NameOf(type) : OtherDutiesName;

    private static string NameOf(Lumina.Excel.Sheets.ContentType type) =>
        DutyTypeNames.GetValueOrDefault(type.RowId) ?? type.Name.ExtractText();

    public static uint DutyTypeIcon(uint dutyTypeId) =>
        dutyTypeId == HuntDutyTypeId ? Windows.Components.HuntTrainLabel.HuntIconId :
        dutyTypeId == FateDutyTypeId ? DutyCategories.FateIconId :
        Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.ContentType>().GetRowOrDefault(dutyTypeId)?.Icon ?? 0;

    public static Tag? Create(TagType type, uint gameId) => type switch
    {
        TagType.Job => Job(gameId),
        TagType.Duty => Duty(gameId),
        TagType.Marker => Marker((EncounterMarker)gameId),
        TagType.CriticalEngagement => CriticalEngagement(gameId),
        TagType.NotoriousMonster => NotoriousMonster(gameId),
        TagType.PhantomJob => PhantomJob(gameId),
        TagType.Area => Area(gameId),
        _ => null,
    };

    public static Tag? CriticalEngagement(uint dynamicEventId)
    {
        if (dynamicEventId == FieldOpRaids.BaldesionArsenalId)
        {
            return FieldOpEventTag(TagType.CriticalEngagement, dynamicEventId, FieldOpRaids.Name(dynamicEventId), FieldOpRaidName, DutyTypeIcon(EurekaContentType));
        }

        if (Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.DynamicEvent>().GetRowOrDefault(dynamicEventId) is not { } engagement)
        {
            return null;
        }

        var isRaid = engagement.EventType.RowId == FieldOpRaids.RaidEventType;
        var iconId = isRaid && FieldOpRaids.IsForkedTower(dynamicEventId) ? DutyTypeIcon(OccultCrescentContentType) : engagement.EventType.ValueNullable?.IconObjective0 ?? 0;
        return FieldOpEventTag(TagType.CriticalEngagement, dynamicEventId, engagement.Name.ExtractText(), isRaid ? FieldOpRaidName : CriticalEngagementName, iconId);
    }

    public static Tag? PhantomJob(uint phantomJobId)
    {
        if (PhantomJobs.Get(phantomJobId) is not { } job)
        {
            return null;
        }

        return new Tag
        {
            Type = TagType.PhantomJob,
            IsDefault = true,
            GameId = phantomJobId,
            Name = PhantomJobs.Code(phantomJobId),
            Description = job.Name,
            IconType = TagIconType.Game,
            IconId = job.IconId,
            Color = Sheets.FindClosestUiColor(PhantomJobColor).Id,
        };
    }

    public static Tag? NotoriousMonster(uint fateId)
    {
        var tag = FieldOpEventTag(TagType.NotoriousMonster, fateId, NotoriousMonsters.Name(fateId), NotoriousMonsterName, DutyTypeIcon(EurekaContentType));
        if (tag != null)
        {
            tag.Description = string.Format(DutyDescriptionFormat, NotoriousMonsterName, NotoriousMonsters.FateName(fateId));
        }

        return tag;
    }

    private static Tag? FieldOpEventTag(TagType type, uint gameId, string? name, string typeName, uint iconId)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        return new Tag
        {
            Type = type,
            IsDefault = true,
            GameId = gameId,
            Name = name,
            Description = string.Format(DutyDescriptionFormat, typeName, name),
            IconType = iconId == 0 ? TagIconType.None : TagIconType.Game,
            IconId = iconId,
            Color = FieldOpUiColor,
        };
    }

    public static IEnumerable<Tag> Markers() =>
        Enum.GetValues<EncounterMarker>().Select(Marker).OfType<Tag>();

    public static Tag? Marker(EncounterMarker marker) => marker switch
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

    private static Tag MarkerTag(EncounterMarker marker, string name, string description, FontAwesomeIcon icon, Vector4 color) => new()
    {
        Type = TagType.Marker,
        IsDefault = true,
        GameId = (uint)marker,
        Name = name,
        Description = description,
        IconType = TagIconType.FontAwesome,
        IconId = (uint)icon,
        Color = Sheets.FindClosestUiColor(color).Id,
    };

    public static Tag? Job(uint jobId)
    {
        if (jobId == 0 || !Sheets.ClassJobs.TryGetValue(jobId, out var job) || string.IsNullOrWhiteSpace(job.Code))
        {
            return null;
        }

        var fullName = TitleCase(job.Name);
        return new Tag
        {
            Type = TagType.Job,
            IsDefault = true,
            GameId = jobId,
            Name = job.Code,
            Description = fullName,
            IconType = TagIconType.Game,
            IconId = JobIconBase + jobId,
            Color = RoleUiColor(jobId),
        };
    }

    public static Tag? Area(uint territoryId)
    {
        if (Plugin.DataManager.GetExcelSheet<Lumina.Excel.Sheets.TerritoryType>().GetRowOrDefault(territoryId) is not { } territory || !AreaUses.Contains(territory.TerritoryIntendedUse.RowId))
        {
            return null;
        }

        var name = territory.PlaceName.ValueNullable?.Name.ExtractText() ?? string.Empty;
        if (string.IsNullOrWhiteSpace(name))
        {
            return null;
        }

        var regionId = territory.PlaceNameRegion.RowId;
        var region = territory.PlaceNameRegion.ValueNullable?.Name.ExtractText() ?? string.Empty;
        var description = string.IsNullOrEmpty(region) ? name : string.Format(DutyDescriptionFormat, region, name);
        if (territory.TerritoryIntendedUse.RowId == GoldSaucerUse || territoryId == KeyboundSquareId)
        {
            return IconArea(territoryId, name, description, DutyTypeIcon(GoldSaucerContentType), DutyTypeUiColors[GoldSaucerContentType]);
        }

        if (territory.TerritoryIntendedUse.RowId == CosmicExplorationUse)
        {
            return IconArea(territoryId, name, description, CosmicExplorationIcon, CosmicExplorationUiColor);
        }

        var areaEmblem = RegionEmblems.OfArea(territoryId);
        var emblem = areaEmblem ?? RegionEmblems.Of(regionId);
        return new Tag
        {
            Type = TagType.Area,
            IsDefault = true,
            GameId = territoryId,
            Name = name,
            Description = description,
            IconType = areaEmblem != null ? TagIconType.Area : emblem == null ? TagIconType.None : TagIconType.Region,
            IconId = areaEmblem != null ? territoryId : regionId,
            Color = territory.TerritoryIntendedUse.RowId == FirmamentUse ? FirmamentUiColor : Sheets.FindClosestUiColor(emblem?.Color ?? AreaColor).Id,
        };
    }

    private static Tag IconArea(uint territoryId, string name, string description, uint iconId, uint color) => new()
    {
        Type = TagType.Area,
        IsDefault = true,
        GameId = territoryId,
        Name = name,
        Description = description,
        IconType = TagIconType.Game,
        IconId = iconId,
        Color = color,
    };

    public static Tag? Duty(uint territoryId)
    {
        if (!Sheets.Locations.TryGetValue(territoryId, out var location) || !location.InContent())
        {
            return null;
        }

        var name = CapitalizeFirst(location.ContentName);
        var iconId = DutyIcon(location.ContentId);
        return new Tag
        {
            Type = TagType.Duty,
            IsDefault = true,
            GameId = territoryId,
            Name = DutyTagName(territoryId, name),
            Description = DutyDescription(location, name),
            IconType = iconId == 0 ? TagIconType.None : TagIconType.Game,
            IconId = iconId,
            Color = DutyUiColor(location),
        };
    }

    private static uint DutyUiColor(LocationData location) => DutyCategories.Of(location.TerritoryId) switch
    {
        DutyCategory.PvP => PvpDutyUiColor,
        DutyCategory.FieldOperation or DutyCategory.FieldOperationRaid => FieldOpUiColor,
        DutyCategory.VariantCriterion => VariantCriterionUiColor,
        _ when location.LocationType == LocationType.HighEndContent => Sheets.FindClosestUiColor(HighEndDutyColor).Id,
        _ => DutyTypeId(location.TerritoryId) is { } dutyTypeId && DutyTypeUiColors.TryGetValue(dutyTypeId, out var color)
            ? color
            : Sheets.FindClosestUiColor(DutyColor).Id,
    };

    private static string DutyTagName(uint territoryId, string dutyName)
    {
        var showsLevel = DutyCategories.Of(territoryId) is DutyCategory.Dungeon or DutyCategory.Guildhest;
        var level = ContentFinderCondition(territoryId)?.ClassJobLevelRequired ?? 0;
        return showsLevel && level > 0 ? string.Format(LevelledDutyNameFormat, level, dutyName) : dutyName;
    }

    private static string DutyDescription(LocationData location, string dutyName)
    {
        var (order, typeName) = DutyType(location.TerritoryId);
        var type = order == UnknownDutyTypeOrder ? GenericDutyTypeName : Singular(typeName);
        var prefix = location.LocationType == LocationType.HighEndContent ? HighEndPrefix : string.Empty;
        return string.Format(DutyDescriptionFormat, prefix + type, dutyName);
    }

    private static string Singular(string pluralName) =>
        pluralName.EndsWith('s') && !pluralName.EndsWith("ss") ? pluralName[..^1] : pluralName;

    private static uint RoleUiColor(uint jobId)
    {
        var role = Sheets.ClassJobSheet.GetRowOrDefault(jobId)?.Role ?? 0;
        return role switch
        {
            TankRole => TankUiColor,
            HealerRole => HealerUiColor,
            0 => CrafterGathererUiColor,
            _ => DamageUiColor,
        };
    }

    private static uint DutyIcon(uint contentId) =>
        Sheets.ContentFinderSheet.GetRowOrDefault(contentId)?.ContentType.ValueNullable?.Icon ?? 0;

    private static string TitleCase(string text) =>
        CultureInfo.CurrentCulture.TextInfo.ToTitleCase(text);

    public static string CapitalizeFirst(string text) =>
        string.IsNullOrEmpty(text) ? text : char.ToUpper(text[0]) + text[1..];

    #endregion
}
