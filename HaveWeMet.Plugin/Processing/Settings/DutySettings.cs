using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class DutySettings
{
    #region Properties

    private static PluginConfig Config => ServiceContext.ConfigService.GetConfig();

    #endregion

    #region Update

    public static void Prune()
    {
        PruneClears(Config.DutyClearDefaults, ClearSettings.BuiltIn);
        PruneLayers(Config.DutyTypeSettings, _ => Defaults(), _ => ClearDefaults());
        PruneLayers(Config.DutySettings, territoryId => ForType(DutyCategories.Of(territoryId)), territoryId => ClearsForType(DutyCategories.Of(territoryId)));
        PruneLayers(Config.FieldOpRaidSettings, _ => ForType(DutyCategory.FieldOperationRaid), _ => ClearsForType(DutyCategory.FieldOperationRaid));
    }

    private static void PruneLayers<TKey>(Dictionary<TKey, DutySettingsLayer> layers, Func<TKey, TrackingSettings> inherited_for, Func<TKey, ClearSettings> inherited_clears_for) where TKey : notnull
    {
        foreach (var (key, layer) in layers.ToList())
        {
            var inherited = inherited_for(key);
            layer.AddPlayers = Unless(layer.AddPlayers, inherited.AddPlayers);
            layer.AddEncounters = Unless(layer.AddEncounters, inherited.AddEncounters);
            layer.ShowClears = Unless(layer.ShowClears, inherited.ShowClears);
            layer.ShowDeaths = Unless(layer.ShowDeaths, inherited.ShowDeaths);
            layer.DefaultCategoryIds = Unless(layer.DefaultCategoryIds, inherited.DefaultGroupIds);
            PruneClears(layer, inherited_clears_for(key));
            if (layer.IsEmpty)
            {
                layers.Remove(key);
            }
        }
    }

    private static void PruneClears(DutySettingsLayer layer, ClearSettings inherited)
    {
        layer.UseClearSettings = Unless(layer.UseClearSettings, inherited.Use);
        layer.ClearedCategoryIds = Unless(layer.ClearedCategoryIds, inherited.GroupIds);
        layer.ClearedTagIds = Unless(layer.ClearedTagIds, inherited.TagIds);
        layer.ClearedDutyColorId = Unless(layer.ClearedDutyColorId, inherited.DutyColorId);
        layer.ClearedDutyIcon = Unless(layer.ClearedDutyIcon, inherited.DutyIcon);
        layer.ClearedPlayerColorId = Unless(layer.ClearedPlayerColorId, inherited.PlayerColorId);
        var ownIcons = layer.ClearedPlayerIcons?.Select((c, i) => i < inherited.PlayerIcons.Count ? Unless(c, inherited.PlayerIcons[i]) : c)
                                                .ToArray();
        layer.ClearedPlayerIcons = ownIcons?.Any(i => i != null) == true ? ownIcons : null;
    }

    private static T? Unless<T>(T? own, T inherited) where T : struct
    {
        return own.Equals(inherited) ? null : own;
    }

    private static List<int>? Unless(List<int>? own, IEnumerable<int> inherited)
    {
        return own != null && own.Order().SequenceEqual(inherited.Order()) ? null : own;
    }

    #endregion

    #region Answers

    public static TrackingSettings For(Territory target_territory)
    {
        if (!target_territory.LocationType.IsDuty())
        {
            return FromLocation(Config.Overworld, LocationType.Overworld);
        }

        var settings = ForDuty(target_territory.TerritoryId);
        var showClears = DutyCategories.HasClears(target_territory.TerritoryId) && (IsHighEnd(target_territory.TerritoryId) || settings.ShowClears);
        return settings with { ShowClears = showClears };
    }

    public static bool ShowsClears(uint territory_id)
    {
        return Sheets.TerritoryLookup.TryGetValue(territory_id, out var foundTerritory) && For(foundTerritory).ShowClears;
    }

    public static bool ShowsDeaths(uint territory_id)
    {
        if (DutyCategories.IsFieldOpVisit(territory_id))
        {
            return Config.FieldOps.ShowDeaths;
        }

        var category = DutyCategories.Of(territory_id);
        if (category == DutyCategory.PvP)
        {
            return PvpSettings.ForTerritory(territory_id).ShowKda;
        }

        var dutyTerritory = DutyCategories.HasDeaths(category) ? Sheets.TerritoryLookup.GetValueOrDefault(territory_id) : null;
        return dutyTerritory != null && dutyTerritory.LocationType.IsDuty() && For(dutyTerritory).ShowDeaths;
    }

    public static TrackingSettings Defaults() => FromLocation(Config.Content, LocationType.Content);

    private static TrackingSettings FromLocation(LocationTrackingConfig location_tracking, LocationType location_type)
    {
        return new TrackingSettings(location_tracking.AddPlayers, location_tracking.AddEncounters, location_tracking.ShowClears, location_tracking.ShowDeaths, location_tracking.DefaultCategoryIds, GroupSource.LocationDefault(location_type));
    }

    public static TrackingSettings ForType(DutyCategory type) => Defaults().With(TypeLayer(type), GroupSource.DutyTypeDefault(type));

    public static TrackingSettings ForDuty(uint territory_id)
    {
        return ForType(DutyCategories.Of(territory_id)).With(DutyLayer(territory_id), GroupSource.DutyDefault(DeepDungeonSets.DutyTerritory(territory_id)));
    }

    public static ClearSettings ClearDefaults() => ClearSettings.BuiltIn.With(Config.DutyClearDefaults);

    public static ClearSettings ClearsForType(DutyCategory type) => ClearDefaults().With(TypeLayer(type));

    public static ClearSettings ClearsFor(uint territory_id) => ClearsForType(DutyCategories.Of(territory_id)).With(DutyLayer(territory_id));

    public static TrackingSettings ForRaid(uint raid_id)
    {
        return ForType(DutyCategory.FieldOperationRaid).With(RaidLayer(raid_id), GroupSource.FieldOpRaidDefault(raid_id));
    }

    public static DutySettingsLayer? TypeLayer(DutyCategory type) => Config.DutyTypeSettings.GetValueOrDefault(type);

    public static DutySettingsLayer? DutyLayer(uint territory_id) => Config.DutySettings.GetValueOrDefault(DeepDungeonSets.DutyTerritory(territory_id));

    public static DutySettingsLayer? RaidLayer(uint raid_id) => Config.FieldOpRaidSettings.GetValueOrDefault(raid_id);

    public static bool IsHighEnd(uint territory_id) => Sheets.TerritoryLookup.GetValueOrDefault(territory_id)?.LocationType == LocationType.HighEndContent;

    public static IEnumerable<Territory> DutiesOf(DutyCategory type)
    {
        return Sheets.TerritoryLookup.Values.Where(l => l.InContent() && DutyCategories.Of(l.TerritoryId) == type)
                                            .DistinctBy(l => l.ContentId)
                                            .DistinctBy(l => DeepDungeonSets.DutyTerritory(l.TerritoryId))
                                            .OrderBy(l => DutyCategories.FinderOrder(l.TerritoryId));
    }

    public static List<DutyChoice> ChoicesOf(DutyCategory type)
    {
        var duties = DutiesOf(type).Select(d => new DutyChoice(DeepDungeonSets.RunName(d.TerritoryId) ?? d.GetName(), d, null))
                                   .ToList();
        if (type != DutyCategory.FieldOperationRaid)
        {
            return duties;
        }

        var raids = FieldOpRaids.All.Select(r => new DutyChoice(r.Name, null, r.Id))
                                    .ToList();
        var delubrumIndex = raids.FindIndex(r => r.RaidId == FieldOpRaids.CastrumLacusLitoreId) + 1;
        raids.InsertRange(delubrumIndex, duties);
        return raids;
    }

    #endregion
}

public readonly record struct TrackingSettings(bool AddPlayers, bool AddEncounters, bool ShowClears, bool ShowDeaths, IReadOnlyList<int> DefaultGroupIds, GroupSource DefaultGroupSource)
{
    #region Answers

    public TrackingSettings With(DutySettingsLayer? layer, GroupSource layer_source)
    {
        return layer == null ? this : new TrackingSettings
        {
            AddPlayers = layer.AddPlayers ?? this.AddPlayers,
            AddEncounters = layer.AddEncounters ?? this.AddEncounters,
            ShowClears = layer.ShowClears ?? this.ShowClears,
            ShowDeaths = layer.ShowDeaths ?? this.ShowDeaths,
            DefaultGroupIds = layer.DefaultCategoryIds ?? this.DefaultGroupIds,
            DefaultGroupSource = layer.DefaultCategoryIds == null ? this.DefaultGroupSource : layer_source,
        };
    }

    #endregion
}

public readonly record struct ClearSettings(bool Use, IReadOnlyList<int> GroupIds, IReadOnlyList<int> TagIds, uint DutyColorId, TagIconChoice DutyIcon, uint PlayerColorId, IReadOnlyList<TagIconChoice> PlayerIcons)
{
    #region Fields

    public const uint NoColorId = 0;
    #endregion

    #region Properties

    public static ClearSettings BuiltIn { get; } = new(false, [], [], NoColorId, default, NoColorId, new TagIconChoice[PlayerConfig.ListIconSlotCount]);

    #endregion

    #region Answers

    public ClearSettings With(DutySettingsLayer? layer)
    {
        return layer == null ? this : new ClearSettings
        {
            Use = layer.UseClearSettings ?? this.Use,
            GroupIds = layer.ClearedCategoryIds ?? this.GroupIds,
            TagIds = layer.ClearedTagIds ?? this.TagIds,
            DutyColorId = layer.ClearedDutyColorId ?? this.DutyColorId,
            DutyIcon = layer.ClearedDutyIcon ?? this.DutyIcon,
            PlayerColorId = layer.ClearedPlayerColorId ?? this.PlayerColorId,
            PlayerIcons = this.MergeIcons(layer.ClearedPlayerIcons),
        };
    }

    private IReadOnlyList<TagIconChoice> MergeIcons(TagIconChoice?[]? own_icons)
    {
        return own_icons == null ? this.PlayerIcons : this.PlayerIcons.Select((c, i) => own_icons.ElementAtOrDefault(i) ?? c)
                                                                      .ToArray();
    }

    #endregion
}
