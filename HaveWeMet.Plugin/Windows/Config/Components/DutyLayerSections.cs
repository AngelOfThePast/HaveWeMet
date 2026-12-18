using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public class DutyLayerSections
{
    #region Fields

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
    private const string RestoreAllLabel = "Restore All Duty Settings to Default";
    private const string RestoreAllQuestion = "Restore every duty setting on this page to its default? This includes Default Duty Settings, every duty type and every individual duty.";
    private const string RestoreLabel = "Restore";
    private const string RestoreAllTooltip = "Restore Default Duty Settings, every duty type and every individual duty to their defaults.";
    private readonly DefaultGroupsRow TypeGroups = new("DutyType");
    private readonly DefaultGroupsRow DutyGroups = new("Duty");
    private readonly ClearSettingsRows DefaultClears = new("Default");
    private readonly ClearSettingsRows TypeClears = new("DutyType");
    private readonly ClearSettingsRows DutyClears = new("Duty");
    private readonly ConfirmPrompt RestoreAllPrompt = new("##RestoreAllDutySettings");
    private readonly DutyCategory[] DutyTypes = DutyCategories.All
        .Where(t => t is not (DutyCategory.FieldOperation or DutyCategory.PvP) &&
                    DutySettings.DutiesOf(t).Any())
        .ToArray();
    private int SelectedTypeIndex;
    private int SelectedDutyIndex;
    private List<DutyChoice> SelectedTypeDuties = [];
    private bool SelectedTypeIsHighEndOnly;

    #endregion

    #region Methods

    public void Draw(IReadOnlyList<Helper.CheckOption> group_options, Action save)
    {
        if (!this.DrawTypePicker(out var type))
        {
            return;
        }

        using (SettingsSection.Begin(DutyTypeHeading))
        {
            DrawLayer(this.TypeTarget(type), this.TypeGroups, this.TypeClears, group_options, save);
        }

        if (!DutyCategories.HasSpecificDuties(type) ||
            this.DrawDutyPicker() is not { } choice)
        {
            return;
        }

        using (SettingsSection.Begin(DutyHeading))
        {
            DrawLayer(ChoiceTarget(type, choice), this.DutyGroups, this.DutyClears, group_options, save);
        }
    }

    public void DrawDefaultClearsAndRestore(IReadOnlyList<Helper.CheckOption> group_options, Action save)
    {
        var target = DefaultTarget();
        this.DefaultClears.Draw(target, group_options, save);
        target.DrawRestore(save);
    }

    private static DutyLayerTarget DefaultTarget()
    {
        var defaults = ServiceContext.ConfigService.GetConfig().DutyClearDefaults;
        return new DutyLayerTarget("Default", defaults, () => defaults, DutySettings.Defaults(), ClearSettings.BuiltIn, null, null,
            GroupSource.LocationDefault(LocationType.Content), false, false, true, () => ServiceContext.ConfigService.GetConfig().RestoreDefaultDutySettings(), true);
    }

    public void DrawRestoreAll(Action save)
    {
        if (Helper.FooterButtonLeft(RestoreAllLabel, RestoreAllTooltip))
        {
            this.RestoreAllPrompt.AskToConfirm(RestoreAllQuestion, RestoreLabel, () => this.RestoreAll(save));
        }

        this.RestoreAllPrompt.Draw();
    }

    private void RestoreAll(Action save)
    {
        ServiceContext.ConfigService.GetConfig().RestoreAllDutySettings();
        this.SelectedTypeIndex = 0;
        this.SelectType();
        save();
    }

    private bool DrawTypePicker(out DutyCategory type)
    {
        var names = this.DutyTypes.Select(DutyCategories.Name)
                                  .Prepend(ChooseDutyType);
        if (Helper.Combo(DutyTypeLabel, nameof(DutyTypeLabel), ref this.SelectedTypeIndex, names, PickerWidth, DutyTypeHelp))
        {
            this.SelectType();
        }

        type = this.SelectedTypeIndex > 0 ? this.DutyTypes[this.SelectedTypeIndex - 1] : default;
        return this.SelectedTypeIndex > 0;
    }

    private void SelectType()
    {
        this.SelectedDutyIndex = 0;
        if (this.SelectedTypeIndex == 0)
        {
            return;
        }

        var type = this.DutyTypes[this.SelectedTypeIndex - 1];
        var duties = DutySettings.DutiesOf(type).ToList();
        this.SelectedTypeIsHighEndOnly = duties.All(d => d.LocationType == LocationType.HighEndContent);
        var dutyChoices = duties.Select(d => new DutyChoice(DeepDungeonSets.RunName(d.TerritoryId) ?? d.GetName(), d, 0))
                                .ToList();
        this.SelectedTypeDuties = type == DutyCategory.FieldOperationRaid ? InReleaseOrder(dutyChoices) : dutyChoices;
    }

    private static List<DutyChoice> InReleaseOrder(List<DutyChoice> delubrum_duties)
    {
        var raids = FieldOpRaids.All.Select(r => new DutyChoice(r.Name, null, r.Id))
                                    .ToList();
        var delubrumIndex = raids.FindIndex(raid => raid.RaidId == FieldOpRaids.CastrumLacusLitoreId) + 1;
        return raids.Take(delubrumIndex)
                    .Concat(delubrum_duties)
                    .Concat(raids.Skip(delubrumIndex))
                    .ToList();
    }

    private DutyChoice? DrawDutyPicker()
    {
        var names = this.SelectedTypeDuties.Select(c => c.Name)
                                           .Prepend(ChooseDuty);
        Helper.Combo(DutyLabel, nameof(DutyLabel), ref this.SelectedDutyIndex, names, PickerWidth, DutyHelp);

        return this.SelectedDutyIndex > 0 ? this.SelectedTypeDuties[this.SelectedDutyIndex - 1] : null;
    }

    private DutyLayerTarget TypeTarget(DutyCategory type)
    {
        return new(
        $"Type{type}",
        DutySettings.TypeLayer(type),
        () => EditLayer(ServiceContext.ConfigService.GetConfig().DutyTypeSettings, type),
        DutySettings.Defaults(),
        DutySettings.ClearDefaults(),
        null,
        null,
        GroupSource.DutyTypeDefault(type),
        DutyCategories.HasClears(type) &&
        !this.SelectedTypeIsHighEndOnly,
        DutyCategories.HasDeaths(type),
        DutyCategories.HasClears(type),
        () => ServiceContext.ConfigService.GetConfig().DutyTypeSettings.Remove(type));
    }

    private static DutyLayerTarget ChoiceTarget(DutyCategory type, DutyChoice choice)
    {
        return choice.Duty is { } duty ? DutyTarget(type, duty) : RaidTarget(choice.RaidId);
    }

    private static DutyLayerTarget RaidTarget(uint raid_id)
    {
        return new(
        $"Raid{raid_id}",
        DutySettings.RaidLayer(raid_id),
        () => EditLayer(ServiceContext.ConfigService.GetConfig().FieldOpRaidSettings, raid_id),
        DutySettings.ForType(DutyCategory.FieldOperationRaid),
        DutySettings.ClearsForType(DutyCategory.FieldOperationRaid),
        DutySettings.TypeLayer(DutyCategory.FieldOperationRaid),
        DutyCategories.Name(DutyCategory.FieldOperationRaid),
        GroupSource.FieldOpRaidDefault(raid_id),
        false,
        true,
        false,
        () => ServiceContext.ConfigService.GetConfig().FieldOpRaidSettings.Remove(raid_id));
    }

    private static DutyLayerTarget DutyTarget(DutyCategory type, LocationData duty)
    {
        return new(
        $"Duty{duty.TerritoryId}",
        DutySettings.DutyLayer(duty.TerritoryId),
        () => EditLayer(ServiceContext.ConfigService.GetConfig().DutySettings, duty.TerritoryId),
        DutySettings.ForType(type),
        DutySettings.ClearsForType(type),
        DutySettings.TypeLayer(type),
        DutyCategories.Name(type),
        GroupSource.DutyDefault(duty.TerritoryId),
        DutyCategories.HasClears(duty.TerritoryId) &&
        duty.LocationType != LocationType.HighEndContent,
        DutyCategories.HasDeaths(type),
        DutyCategories.HasClears(duty.TerritoryId),
        () => ServiceContext.ConfigService.GetConfig().DutySettings.Remove(duty.TerritoryId));
    }

    private static DutySettingsLayer EditLayer<TKey>(Dictionary<TKey, DutySettingsLayer> layers, TKey key) where TKey : notnull
    {
        if (!layers.TryGetValue(key, out var layer))
        {
            layers[key] = layer = new DutySettingsLayer();
        }

        return layer;
    }

    private static void DrawLayer(DutyLayerTarget target, DefaultGroupsRow groups, ClearSettingsRows clears, IReadOnlyList<Helper.CheckOption> group_options, Action save)
    {
        target.DrawToggle(Language.AddPlayers, layer => layer.AddPlayers, (layer, value) => layer.AddPlayers = value, target.Inherited.AddPlayers, save);
        target.DrawToggle(Language.AddEncounters, layer => layer.AddEncounters, (layer, value) => layer.AddEncounters = value, target.Inherited.AddEncounters, save);
        if (target.CanShowClears)
        {
            target.DrawToggle(SettingHelp.ShowClears, layer => layer.ShowClears, (layer, value) => layer.ShowClears = value, target.Inherited.ShowClears, save);
        }

        if (target.CanShowDeaths)
        {
            target.DrawToggle(SettingHelp.ShowDeaths, layer => layer.ShowDeaths, (layer, value) => layer.ShowDeaths = value, target.Inherited.ShowDeaths, save);
        }

        DrawGroups(target, groups, group_options, save);
        clears.Draw(target, group_options, save);
        target.DrawRestore(save);
    }

    private static void DrawGroups(DutyLayerTarget target, DefaultGroupsRow groups, IReadOnlyList<Helper.CheckOption> group_options, Action save)
    {
        var own = target.Layer?.DefaultCategoryIds;
        var groupIds = (own ?? target.Inherited.DefaultGroupIds).ToList();
        groups.Draw(
            group_options,
            groupIds,
            target.GroupSource,
            DefaultGroupsHelp,
            () => target.Change(layer => layer.DefaultCategoryIds = groupIds, save),
            () => target.BeginChoice($"{target.Key}_Groups", own == null, layer => layer.DefaultCategoryIds, layer => layer.DefaultCategoryIds = null, save));
    }

    #endregion

    #region Nested Classes

    private readonly record struct DutyChoice(string Name, LocationData? Duty, uint RaidId);

    #endregion
}
