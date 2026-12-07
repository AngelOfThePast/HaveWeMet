using System;
using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Data;
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Resource;
using HaveWeMet.Windows.Components;

namespace HaveWeMet.Windows.Config.Components;

public class DutyLayerSections
{
    private const string DutyTypeLabel = "Duty Type";
    private const string DutyLabel = "Specific Duty";
    private const string ChooseDutyType = "Choose a duty type";
    private const string ChooseDuty = "Choose a duty";
    private const string DutyTypeHeading = "Duty Type Settings";
    private const string DutyHeading = "Specific Duty Settings";
    private const string DutyTypeHelp = "Pick a duty type to give it its own settings.";
    private const string DutyHelp = "Pick a duty to give it its own settings.";
    private const string DefaultGroupsHelp = "The groups new players met in these duties are placed in.";
    private const int PickerWidth = 250;

    private readonly DefaultGroupsRow TypeGroups = new("DutyType");
    private readonly DefaultGroupsRow DutyGroups = new("Duty");
    private readonly DutyCategory[] DutyTypes = DutyCategories.All
        .Where(type => type != DutyCategory.FieldOperation && DutySettings.DutiesOf(type).Any())
        .ToArray();

    private int SelectedTypeIndex;
    private int SelectedDutyIndex;
    private List<DutyChoice> SelectedTypeDuties = [];
    private bool SelectedTypeIsHighEndOnly;

    private readonly record struct DutyChoice(string Name, LocationData? Duty, uint RaidId);

    private readonly record struct LayerTarget(
        string Key,
        DutySettingsLayer? Layer,
        Func<DutySettingsLayer> Edit,
        TrackingSettings Inherited,
        DutySettingsLayer? ParentLayer,
        string? ParentName,
        GroupSource GroupSource,
        bool CanShowClears,
        bool CanShowDeaths)
    {
        public string SourceLabel(Func<DutySettingsLayer, object?> field) =>
            InheritChoice.SourceLabel(ParentLayer != null && field(ParentLayer) != null ? ParentName : null);
    }

    public void Draw(IReadOnlyList<Helper.CheckOption> groupOptions, Action save)
    {
        if (!DrawTypePicker(out var type))
            return;

        using (SettingsSection.Begin(DutyTypeHeading))
            DrawLayer(TypeTarget(type), TypeGroups, groupOptions, save);

        if (!DutyCategories.HasSpecificDuties(type) || DrawDutyPicker() is not { } choice)
            return;

        using (SettingsSection.Begin(DutyHeading))
            DrawLayer(ChoiceTarget(type, choice), DutyGroups, groupOptions, save);
    }

    private bool DrawTypePicker(out DutyCategory type)
    {
        var names = DutyTypes.Select(DutyCategories.Name).Prepend(ChooseDutyType);
        if (Helper.Combo(DutyTypeLabel, nameof(DutyTypeLabel), ref SelectedTypeIndex, names, PickerWidth, DutyTypeHelp))
            SelectType();

        type = SelectedTypeIndex > 0 ? DutyTypes[SelectedTypeIndex - 1] : default;
        return SelectedTypeIndex > 0;
    }

    private void SelectType()
    {
        SelectedDutyIndex = 0;
        if (SelectedTypeIndex == 0)
            return;

        var type = DutyTypes[SelectedTypeIndex - 1];
        var duties = DutySettings.DutiesOf(type).ToList();
        SelectedTypeIsHighEndOnly = duties.All(duty => duty.LocationType == LocationType.HighEndContent);
        var dutyChoices = duties.Select(duty => new DutyChoice(duty.GetName(), duty, 0)).ToList();
        SelectedTypeDuties = type == DutyCategory.FieldOperationRaid ? InReleaseOrder(dutyChoices) : dutyChoices;
    }

    private static List<DutyChoice> InReleaseOrder(List<DutyChoice> delubrumDuties)
    {
        var raids = FieldOpRaids.All.Select(raid => new DutyChoice(raid.Name, null, raid.Id)).ToList();
        var delubrumIndex = raids.FindIndex(raid => raid.RaidId == FieldOpRaids.CastrumLacusLitoreId) + 1;
        return raids.Take(delubrumIndex).Concat(delubrumDuties).Concat(raids.Skip(delubrumIndex)).ToList();
    }

    private DutyChoice? DrawDutyPicker()
    {
        var names = SelectedTypeDuties.Select(choice => choice.Name).Prepend(ChooseDuty);
        Helper.Combo(DutyLabel, nameof(DutyLabel), ref SelectedDutyIndex, names, PickerWidth, DutyHelp);

        return SelectedDutyIndex > 0 ? SelectedTypeDuties[SelectedDutyIndex - 1] : null;
    }

    private LayerTarget TypeTarget(DutyCategory type) => new(
        $"Type{type}",
        DutySettings.TypeLayer(type),
        () => EditLayer(ServiceContext.ConfigService.GetConfig().DutyTypeSettings, type),
        DutySettings.Defaults(),
        null,
        null,
        GroupSource.DutyTypeDefault(type),
        DutyCategories.HasClears(type) && !SelectedTypeIsHighEndOnly,
        DutyCategories.HasDeaths(type));

    private static LayerTarget ChoiceTarget(DutyCategory type, DutyChoice choice) =>
        choice.Duty is { } duty ? DutyTarget(type, duty) : RaidTarget(choice.RaidId);

    private static LayerTarget RaidTarget(uint raidId) => new(
        $"Raid{raidId}",
        DutySettings.RaidLayer(raidId),
        () => EditLayer(ServiceContext.ConfigService.GetConfig().FieldOpRaidSettings, raidId),
        DutySettings.ForType(DutyCategory.FieldOperationRaid),
        DutySettings.TypeLayer(DutyCategory.FieldOperationRaid),
        DutyCategories.Name(DutyCategory.FieldOperationRaid),
        GroupSource.FieldOpRaidDefault(raidId),
        false,
        true);

    private static LayerTarget DutyTarget(DutyCategory type, LocationData duty) => new(
        $"Duty{duty.TerritoryId}",
        DutySettings.DutyLayer(duty.TerritoryId),
        () => EditLayer(ServiceContext.ConfigService.GetConfig().DutySettings, duty.TerritoryId),
        DutySettings.ForType(type),
        DutySettings.TypeLayer(type),
        DutyCategories.Name(type),
        GroupSource.DutyDefault(duty.TerritoryId),
        DutyCategories.HasClears(type) && duty.LocationType != LocationType.HighEndContent,
        DutyCategories.HasDeaths(type));

    private static DutySettingsLayer EditLayer<TKey>(Dictionary<TKey, DutySettingsLayer> layers, TKey key) where TKey : notnull
    {
        if (!layers.TryGetValue(key, out var layer))
            layers[key] = layer = new DutySettingsLayer();

        return layer;
    }

    private static void DrawLayer(LayerTarget target, DefaultGroupsRow groups, IReadOnlyList<Helper.CheckOption> groupOptions, Action save)
    {
        DrawToggle(Language.AddPlayers, target, layer => layer.AddPlayers, (layer, value) => layer.AddPlayers = value, target.Inherited.AddPlayers, save);
        DrawToggle(Language.AddEncounters, target, layer => layer.AddEncounters, (layer, value) => layer.AddEncounters = value, target.Inherited.AddEncounters, save);
        if (target.CanShowClears)
            DrawToggle(SettingHelp.ShowClears, target, layer => layer.ShowClears, (layer, value) => layer.ShowClears = value, target.Inherited.ShowClears, save);

        if (target.CanShowDeaths)
            DrawToggle(SettingHelp.ShowDeaths, target, layer => layer.ShowDeaths, (layer, value) => layer.ShowDeaths = value, target.Inherited.ShowDeaths, save);
        DrawGroups(target, groups, groupOptions, save);
    }

    private static void DrawToggle(string label, LayerTarget target, Func<DutySettingsLayer, bool?> field, Action<DutySettingsLayer, bool?> setField, bool inherited, Action save)
    {
        var own = target.Layer == null ? null : field(target.Layer);
        var value = own ?? inherited;
        var key = $"{target.Key}_{label}";
        using var row = Helper.BeginSettingRow(label, $"###{key}_Row");
        using var choice = BeginChoice(key, target, own == null, layer => field(layer), layer => setField(layer, null), save);
        if (Helper.Toggle($"##{key}_Toggle", ref value))
            Change(target, layer => setField(layer, value), save);
    }

    private static void DrawGroups(LayerTarget target, DefaultGroupsRow groups, IReadOnlyList<Helper.CheckOption> groupOptions, Action save)
    {
        var own = target.Layer?.DefaultCategoryIds;
        var groupIds = (own ?? target.Inherited.DefaultGroupIds).ToList();
        groups.Draw(
            groupOptions,
            groupIds,
            target.GroupSource,
            DefaultGroupsHelp,
            () => Change(target, layer => layer.DefaultCategoryIds = groupIds, save),
            () => BeginChoice($"{target.Key}_Groups", target, own == null, layer => layer.DefaultCategoryIds, layer => layer.DefaultCategoryIds = null, save));
    }

    private static InheritChoice BeginChoice(string key, LayerTarget target, bool isInheriting, Func<DutySettingsLayer, object?> field, Action<DutySettingsLayer> reset, Action save)
    {
        var choice = InheritChoice.Begin(key, isInheriting, target.SourceLabel(field), out var resetClicked);
        if (resetClicked)
            Change(target, reset, save);

        return choice;
    }

    private static void Change(LayerTarget target, Action<DutySettingsLayer> change, Action save)
    {
        change(target.Edit());
        save();
    }
}
