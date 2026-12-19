using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public readonly record struct TrackingSettings(bool AddPlayers, bool AddEncounters, bool ShowClears, bool ShowDeaths, IReadOnlyList<int> DefaultGroupIds, GroupSource DefaultGroupSource)
{
    #region Methods

    public TrackingSettings With(DutySettingsLayer? layer, GroupSource layer_source)
    {
        if (layer == null)
        {
            return this;
        }

        return new TrackingSettings(
            layer.AddPlayers ?? this.AddPlayers,
            layer.AddEncounters ?? this.AddEncounters,
            layer.ShowClears ?? this.ShowClears,
            layer.ShowDeaths ?? this.ShowDeaths,
            layer.DefaultCategoryIds ?? this.DefaultGroupIds,
            layer.DefaultCategoryIds == null ? this.DefaultGroupSource : layer_source);
    }

    #endregion
}

public readonly record struct ClearSettings(bool Use, IReadOnlyList<int> GroupIds, IReadOnlyList<int> TagIds, uint DutyColorId, TagIconChoice DutyIcon, uint PlayerColorId, IReadOnlyList<TagIconChoice> PlayerIcons)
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
            layer.UseClearSettings ?? this.Use,
            layer.ClearedCategoryIds ?? this.GroupIds,
            layer.ClearedTagIds ?? this.TagIds,
            layer.ClearedDutyColorId ?? this.DutyColorId,
            layer.ClearedDutyIcon ?? this.DutyIcon,
            layer.ClearedPlayerColorId ?? this.PlayerColorId,
            this.MergeIcons(layer.ClearedPlayerIcons));
    }

    private IReadOnlyList<TagIconChoice> MergeIcons(TagIconChoice?[]? own_icons)
    {
        if (own_icons == null)
        {
            return this.PlayerIcons;
        }

        return this.PlayerIcons.Select((i, s) => s < own_icons.Length ? own_icons[s] ?? i : i)
                               .ToArray();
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
        var showClears = DutyCategories.HasClears(location.TerritoryId) &&
                         (IsHighEnd(location.TerritoryId) ||
                          settings.ShowClears);
        return settings with { ShowClears = showClears };
    }

    public static bool ShowsClears(uint territory_id)
    {
        return Sheets.Locations.TryGetValue(territory_id, out var location) &&
               For(location).ShowClears;
    }

    public static bool ShowsDeaths(uint territory_id)
    {
        if (DutyCategories.IsFieldOpVisit(territory_id))
        {
            return Config.FieldOps.ShowDeaths;
        }

        if (DutyCategories.Of(territory_id) == DutyCategory.PvP)
        {
            return PvpSettings.ForTerritory(territory_id).ShowKda;
        }

        return DutyCategories.HasDeaths(DutyCategories.Of(territory_id)) &&
               Sheets.Locations.TryGetValue(territory_id, out var location) &&
               location.LocationType.IsDuty() &&
               For(location).ShowDeaths;
    }

    public static TrackingSettings Defaults()
    {
        return FromLocation(Config.Content, LocationType.Content);
    }

    public static TrackingSettings ForType(DutyCategory type)
    {
        return Defaults().With(TypeLayer(type), GroupSource.DutyTypeDefault(type));
    }

    public static TrackingSettings ForDuty(uint territory_id)
    {
        return ForType(DutyCategories.Of(territory_id)).With(DutyLayer(territory_id), GroupSource.DutyDefault(DeepDungeonSets.DutyTerritory(territory_id)));
    }

    public static ClearSettings ClearDefaults()
    {
        return ClearSettings.BuiltIn.With(Config.DutyClearDefaults);
    }

    public static ClearSettings ClearsForType(DutyCategory type)
    {
        return ClearDefaults().With(TypeLayer(type));
    }

    public static ClearSettings ClearsFor(uint territory_id)
    {
        return ClearsForType(DutyCategories.Of(territory_id)).With(DutyLayer(territory_id));
    }

    public static TrackingSettings ForRaid(uint raid_id)
    {
        return ForType(DutyCategory.FieldOperationRaid).With(RaidLayer(raid_id), GroupSource.FieldOpRaidDefault(raid_id));
    }

    public static DutySettingsLayer? TypeLayer(DutyCategory type)
    {
        return Config.DutyTypeSettings.GetValueOrDefault(type);
    }

    public static DutySettingsLayer? DutyLayer(uint territory_id)
    {
        return Config.DutySettings.GetValueOrDefault(DeepDungeonSets.DutyTerritory(territory_id));
    }

    public static DutySettingsLayer? RaidLayer(uint raid_id)
    {
        return Config.FieldOpRaidSettings.GetValueOrDefault(raid_id);
    }

    public static bool IsHighEnd(uint territory_id)
    {
        return Sheets.Locations.TryGetValue(territory_id, out var location) &&
               location.LocationType == LocationType.HighEndContent;
    }

    public static IEnumerable<LocationData> DutiesOf(DutyCategory type)
    {
        return Sheets.Locations.Values
            .Where(l => l.InContent() &&
                        DutyCategories.Of(l.TerritoryId) == type)
            .DistinctBy(l => l.ContentId)
            .DistinctBy(l => DeepDungeonSets.DutyTerritory(l.TerritoryId))
            .OrderBy(l => DutyCategories.FinderOrder(l.TerritoryId));
    }

    public static List<DutyChoice> ChoicesOf(DutyCategory type)
    {
        var duties = DutiesOf(type).Select(d => new DutyChoice(DeepDungeonSets.RunName(d.TerritoryId) ?? d.GetName(), d, null))
                                   .ToList();
        if (type == DutyCategory.FieldOperationRaid)
        {
            return InReleaseOrder(duties);
        }

        return duties;
    }

    private static List<DutyChoice> InReleaseOrder(List<DutyChoice> delubrum_duties)
    {
        var raids = FieldOpRaids.All.Select(r => new DutyChoice(r.Name, null, r.Id))
                                    .ToList();
        var delubrumIndex = raids.FindIndex(r => r.RaidId == FieldOpRaids.CastrumLacusLitoreId) + 1;
        return raids.Take(delubrumIndex)
                    .Concat(delubrum_duties)
                    .Concat(raids.Skip(delubrumIndex))
                    .ToList();
    }

    public static void Prune()
    {
        var config = Config;
        PruneClears(config.DutyClearDefaults, ClearSettings.BuiltIn);
        PruneLayers(config.DutyTypeSettings, _ => Defaults(), _ => ClearDefaults());
        PruneLayers(config.DutySettings, territoryId => ForType(DutyCategories.Of(territoryId)), territoryId => ClearsForType(DutyCategories.Of(territoryId)));
        PruneLayers(config.FieldOpRaidSettings, _ => ForType(DutyCategory.FieldOperationRaid), _ => ClearsForType(DutyCategory.FieldOperationRaid));
    }

    private static void PruneLayers<TKey>(Dictionary<TKey, DutySettingsLayer> layers, System.Func<TKey, TrackingSettings> inherited_for, System.Func<TKey, ClearSettings> inherited_clears_for) where TKey : notnull
    {
        foreach (var (key, layer) in layers.ToList())
        {
            PruneLayer(layer, inherited_for(key));
            PruneClears(layer, inherited_clears_for(key));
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

        if (layer.DefaultCategoryIds != null &&
            SameGroups(layer.DefaultCategoryIds, inherited.DefaultGroupIds))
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

        if (layer.ClearedCategoryIds != null &&
            SameGroups(layer.ClearedCategoryIds, inherited.GroupIds))
        {
            layer.ClearedCategoryIds = null;
        }

        if (layer.ClearedTagIds != null &&
            SameGroups(layer.ClearedTagIds, inherited.TagIds))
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

        for (var slot = 0; slot < icons.Length &&
                           slot < inherited.Count; slot++)
        {
            if (icons[slot] == inherited[slot])
            {
                icons[slot] = null;
            }
        }

        if (icons.All(i => i == null))
        {
            layer.ClearedPlayerIcons = null;
        }
    }

    private static bool SameGroups(IEnumerable<int> first, IEnumerable<int> second)
    {
        return first.Order()
                    .SequenceEqual(second.Order());
    }

    private static TrackingSettings FromLocation(TrackingLocationConfig config, LocationType location_type)
    {
        return new(config.AddPlayers, config.AddEncounters, config.ShowClears, config.ShowDeaths, config.DefaultCategoryIds, GroupSource.LocationDefault(location_type));
    }

    #endregion
}
