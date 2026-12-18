using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Data;
using HaveWeMet.Extensions;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public readonly record struct TrackingSettings(
    bool AddPlayers,
    bool AddEncounters,
    bool ShowClears,
    bool ShowDeaths,
    IReadOnlyList<int> DefaultGroupIds,
    GroupSource DefaultGroupSource)
{
    #region Methods

    public TrackingSettings With(DutySettingsLayer? layer, GroupSource layerSource)
    {
        if (layer == null)
        {
            return this;
        }

        return new TrackingSettings(
            layer.AddPlayers ?? AddPlayers,
            layer.AddEncounters ?? AddEncounters,
            layer.ShowClears ?? ShowClears,
            layer.ShowDeaths ?? ShowDeaths,
            layer.DefaultCategoryIds ?? DefaultGroupIds,
            layer.DefaultCategoryIds == null ? DefaultGroupSource : layerSource);
    }

    #endregion
}

public readonly record struct ClearSettings(
    bool Use,
    IReadOnlyList<int> GroupIds,
    IReadOnlyList<int> TagIds,
    uint DutyColorId,
    TagIconChoice DutyIcon,
    uint PlayerColorId,
    IReadOnlyList<TagIconChoice> PlayerIcons)
{
    #region Fields

    public const uint NoColorId = 0;
    public static readonly ClearSettings BuiltIn = new(
        false, [], [], NoColorId, default, NoColorId, new TagIconChoice[PlayerConfig.ListIconSlotCount]);

    #endregion

    #region Methods

    public ClearSettings With(DutySettingsLayer? layer)
    {
        if (layer == null)
        {
            return this;
        }

        return new ClearSettings(
            layer.UseClearSettings ?? Use,
            layer.ClearedCategoryIds ?? GroupIds,
            layer.ClearedTagIds ?? TagIds,
            layer.ClearedDutyColorId ?? DutyColorId,
            layer.ClearedDutyIcon ?? DutyIcon,
            layer.ClearedPlayerColorId ?? PlayerColorId,
            MergeIcons(layer.ClearedPlayerIcons));
    }

    private IReadOnlyList<TagIconChoice> MergeIcons(TagIconChoice?[]? ownIcons)
    {
        if (ownIcons == null)
        {
            return PlayerIcons;
        }

        return PlayerIcons.Select((icon, slot) => slot < ownIcons.Length ? ownIcons[slot] ?? icon : icon).ToArray();
    }

    #endregion
}

public static class DutySettings
{
    #region Properties

    private static PluginConfig Config => ServiceContext.ConfigService.GetConfig();

    #endregion

    #region Methods

    public static TrackingSettings For(LocationData location)
    {
        if (!location.LocationType.IsDuty())
        {
            return FromLocation(Config.Overworld, LocationType.Overworld);
        }

        var settings = ForDuty(location.TerritoryId);
        var showClears = DutyCategories.HasClears(location.TerritoryId) && (IsHighEnd(location.TerritoryId) || settings.ShowClears);
        return settings with { ShowClears = showClears };
    }

    public static bool ShowsClears(uint territoryId) =>
        Sheets.Locations.TryGetValue(territoryId, out var location) && For(location).ShowClears;

    public static bool ShowsDeaths(uint territoryId)
    {
        if (DutyCategories.IsFieldOpVisit(territoryId))
        {
            return Config.FieldOps.ShowDeaths;
        }

        if (DutyCategories.Of(territoryId) == DutyCategory.PvP)
        {
            return PvpSettings.ForTerritory(territoryId).ShowKda;
        }

        return DutyCategories.HasDeaths(DutyCategories.Of(territoryId))
            && Sheets.Locations.TryGetValue(territoryId, out var location) && location.LocationType.IsDuty() && For(location).ShowDeaths;
    }

    public static TrackingSettings Defaults() => FromLocation(Config.Content, LocationType.Content);

    public static TrackingSettings ForType(DutyCategory type) =>
        Defaults().With(TypeLayer(type), GroupSource.DutyTypeDefault(type));

    public static TrackingSettings ForDuty(uint territoryId) =>
        ForType(DutyCategories.Of(territoryId)).With(DutyLayer(territoryId), GroupSource.DutyDefault(DeepDungeonSets.DutyTerritory(territoryId)));

    public static ClearSettings ClearDefaults() => ClearSettings.BuiltIn.With(Config.DutyClearDefaults);

    public static ClearSettings ClearsForType(DutyCategory type) => ClearDefaults().With(TypeLayer(type));

    public static ClearSettings ClearsFor(uint territoryId) =>
        ClearsForType(DutyCategories.Of(territoryId)).With(DutyLayer(territoryId));

    public static TrackingSettings ForRaid(uint raidId) =>
        ForType(DutyCategory.FieldOperationRaid).With(RaidLayer(raidId), GroupSource.FieldOpRaidDefault(raidId));

    public static DutySettingsLayer? TypeLayer(DutyCategory type) => Config.DutyTypeSettings.GetValueOrDefault(type);

    public static DutySettingsLayer? DutyLayer(uint territoryId) => Config.DutySettings.GetValueOrDefault(DeepDungeonSets.DutyTerritory(territoryId));

    public static DutySettingsLayer? RaidLayer(uint raidId) => Config.FieldOpRaidSettings.GetValueOrDefault(raidId);

    public static bool IsHighEnd(uint territoryId) =>
        Sheets.Locations.TryGetValue(territoryId, out var location) && location.LocationType == LocationType.HighEndContent;

    public static IEnumerable<LocationData> DutiesOf(DutyCategory type) =>
        Sheets.Locations.Values
            .Where(location => location.InContent() && DutyCategories.Of(location.TerritoryId) == type)
            .DistinctBy(location => location.ContentId)
            .DistinctBy(location => DeepDungeonSets.DutyTerritory(location.TerritoryId))
            .OrderBy(location => DutyCategories.FinderOrder(location.TerritoryId));

    public static void Prune()
    {
        var config = Config;
        PruneClears(config.DutyClearDefaults, ClearSettings.BuiltIn);
        PruneLayers(config.DutyTypeSettings, _ => Defaults(), _ => ClearDefaults());
        PruneLayers(config.DutySettings, territoryId => ForType(DutyCategories.Of(territoryId)), territoryId => ClearsForType(DutyCategories.Of(territoryId)));
        PruneLayers(config.FieldOpRaidSettings, _ => ForType(DutyCategory.FieldOperationRaid), _ => ClearsForType(DutyCategory.FieldOperationRaid));
    }

    private static void PruneLayers<TKey>(Dictionary<TKey, DutySettingsLayer> layers, System.Func<TKey, TrackingSettings> inheritedFor, System.Func<TKey, ClearSettings> inheritedClearsFor) where TKey : notnull
    {
        foreach (var (key, layer) in layers.ToList())
        {
            PruneLayer(layer, inheritedFor(key));
            PruneClears(layer, inheritedClearsFor(key));
            if (layer.IsEmpty)
            {
                layers.Remove(key);
            }
        }
    }

    private static void PruneLayer(DutySettingsLayer layer, TrackingSettings inherited)
    {
        if (layer.AddPlayers == inherited.AddPlayers)
        {
            layer.AddPlayers = null;
        }

        if (layer.AddEncounters == inherited.AddEncounters)
        {
            layer.AddEncounters = null;
        }

        if (layer.ShowClears == inherited.ShowClears)
        {
            layer.ShowClears = null;
        }

        if (layer.ShowDeaths == inherited.ShowDeaths)
        {
            layer.ShowDeaths = null;
        }

        if (layer.DefaultCategoryIds != null && SameGroups(layer.DefaultCategoryIds, inherited.DefaultGroupIds))
        {
            layer.DefaultCategoryIds = null;
        }
    }

    private static void PruneClears(DutySettingsLayer layer, ClearSettings inherited)
    {
        if (layer.UseClearSettings == inherited.Use)
        {
            layer.UseClearSettings = null;
        }

        if (layer.ClearedCategoryIds != null && SameGroups(layer.ClearedCategoryIds, inherited.GroupIds))
        {
            layer.ClearedCategoryIds = null;
        }

        if (layer.ClearedTagIds != null && SameGroups(layer.ClearedTagIds, inherited.TagIds))
        {
            layer.ClearedTagIds = null;
        }

        if (layer.ClearedDutyColorId == inherited.DutyColorId)
        {
            layer.ClearedDutyColorId = null;
        }

        if (layer.ClearedDutyIcon == inherited.DutyIcon)
        {
            layer.ClearedDutyIcon = null;
        }

        if (layer.ClearedPlayerColorId == inherited.PlayerColorId)
        {
            layer.ClearedPlayerColorId = null;
        }

        PruneIcons(layer, inherited.PlayerIcons);
    }

    private static void PruneIcons(DutySettingsLayer layer, IReadOnlyList<TagIconChoice> inherited)
    {
        var icons = layer.ClearedPlayerIcons;
        if (icons == null)
        {
            return;
        }

        for (var slot = 0; slot < icons.Length && slot < inherited.Count; slot++)
        {
            if (icons[slot] == inherited[slot])
            {
                icons[slot] = null;
            }
        }

        if (icons.All(icon => icon == null))
        {
            layer.ClearedPlayerIcons = null;
        }
    }

    private static bool SameGroups(IEnumerable<int> first, IEnumerable<int> second) =>
        first.Order().SequenceEqual(second.Order());

    private static TrackingSettings FromLocation(TrackingLocationConfig config, LocationType locationType) =>
        new(config.AddPlayers, config.AddEncounters, config.ShowClears, config.ShowDeaths, config.DefaultCategoryIds, GroupSource.LocationDefault(locationType));

    #endregion
}
