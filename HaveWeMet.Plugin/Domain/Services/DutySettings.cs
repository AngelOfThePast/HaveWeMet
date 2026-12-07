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
    public TrackingSettings With(DutySettingsLayer? layer, GroupSource layerSource)
    {
        if (layer == null)
            return this;

        return new TrackingSettings(
            layer.AddPlayers ?? AddPlayers,
            layer.AddEncounters ?? AddEncounters,
            layer.ShowClears ?? ShowClears,
            layer.ShowDeaths ?? ShowDeaths,
            layer.DefaultCategoryIds ?? DefaultGroupIds,
            layer.DefaultCategoryIds == null ? DefaultGroupSource : layerSource);
    }
}

public static class DutySettings
{
    private static PluginConfig Config => ServiceContext.ConfigService.GetConfig();

    public static TrackingSettings For(LocationData location)
    {
        if (!location.LocationType.IsDuty())
            return FromLocation(Config.Overworld, LocationType.Overworld);

        var settings = ForDuty(location.TerritoryId);
        var showClears = DutyCategories.HasClears(DutyCategories.Of(location.TerritoryId)) && (IsHighEnd(location.TerritoryId) || settings.ShowClears);
        return settings with { ShowClears = showClears };
    }

    public static bool ShowsClears(uint territoryId) =>
        Sheets.Locations.TryGetValue(territoryId, out var location) && For(location).ShowClears;

    public static bool ShowsDeaths(uint territoryId)
    {
        if (DutyCategories.IsFieldOpVisit(territoryId))
            return Config.FieldOps.ShowDeaths;

        return DutyCategories.HasDeaths(DutyCategories.Of(territoryId))
            && Sheets.Locations.TryGetValue(territoryId, out var location) && location.LocationType.IsDuty() && For(location).ShowDeaths;
    }

    public static TrackingSettings Defaults() => FromLocation(Config.Content, LocationType.Content);

    public static TrackingSettings ForType(DutyCategory type) =>
        Defaults().With(TypeLayer(type), GroupSource.DutyTypeDefault(type));

    public static TrackingSettings ForDuty(uint territoryId) =>
        ForType(DutyCategories.Of(territoryId)).With(DutyLayer(territoryId), GroupSource.DutyDefault(territoryId));

    public static TrackingSettings ForRaid(uint raidId) =>
        ForType(DutyCategory.FieldOperationRaid).With(RaidLayer(raidId), GroupSource.FieldOpRaidDefault(raidId));

    public static DutySettingsLayer? TypeLayer(DutyCategory type) => Config.DutyTypeSettings.GetValueOrDefault(type);

    public static DutySettingsLayer? DutyLayer(uint territoryId) => Config.DutySettings.GetValueOrDefault(territoryId);

    public static DutySettingsLayer? RaidLayer(uint raidId) => Config.FieldOpRaidSettings.GetValueOrDefault(raidId);

    public static bool IsHighEnd(uint territoryId) =>
        Sheets.Locations.TryGetValue(territoryId, out var location) && location.LocationType == LocationType.HighEndContent;

    public static IEnumerable<LocationData> DutiesOf(DutyCategory type) =>
        Sheets.Locations.Values
            .Where(location => location.InContent() && DutyCategories.Of(location.TerritoryId) == type)
            .DistinctBy(location => location.ContentId)
            .OrderBy(location => DutyCategories.FinderOrder(location.TerritoryId));

    public static void Prune()
    {
        var config = Config;
        PruneLayers(config.DutyTypeSettings, _ => Defaults());
        PruneLayers(config.DutySettings, territoryId => ForType(DutyCategories.Of(territoryId)));
        PruneLayers(config.FieldOpRaidSettings, _ => ForType(DutyCategory.FieldOperationRaid));
    }

    private static void PruneLayers<TKey>(Dictionary<TKey, DutySettingsLayer> layers, System.Func<TKey, TrackingSettings> inheritedFor) where TKey : notnull
    {
        foreach (var (key, layer) in layers.ToList())
        {
            PruneLayer(layer, inheritedFor(key));
            if (layer.IsEmpty)
                layers.Remove(key);
        }
    }

    private static void PruneLayer(DutySettingsLayer layer, TrackingSettings inherited)
    {
        if (layer.AddPlayers == inherited.AddPlayers)
            layer.AddPlayers = null;
        if (layer.AddEncounters == inherited.AddEncounters)
            layer.AddEncounters = null;
        if (layer.ShowClears == inherited.ShowClears)
            layer.ShowClears = null;
        if (layer.ShowDeaths == inherited.ShowDeaths)
            layer.ShowDeaths = null;
        if (layer.DefaultCategoryIds != null && SameGroups(layer.DefaultCategoryIds, inherited.DefaultGroupIds))
            layer.DefaultCategoryIds = null;
    }

    private static bool SameGroups(IEnumerable<int> first, IEnumerable<int> second) =>
        first.Order().SequenceEqual(second.Order());

    private static TrackingSettings FromLocation(TrackingLocationConfig config, LocationType locationType) =>
        new(config.AddPlayers, config.AddEncounters, config.ShowClears, config.ShowDeaths, config.DefaultCategoryIds, GroupSource.LocationDefault(locationType));
}
