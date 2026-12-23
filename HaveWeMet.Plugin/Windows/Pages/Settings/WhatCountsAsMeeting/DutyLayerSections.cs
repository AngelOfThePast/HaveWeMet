using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public class DutyLayerSections
{
    #region Fields

    private const int PickerWidth = 250;
    private int SelectedTypeIndex;
    private int SelectedDutyIndex;

    #endregion

    #region Properties

    private DefaultGroupsRow TypeGroups { get; } = new("DutyType");
    private DefaultGroupsRow DutyGroups { get; } = new("Duty");
    private ClearSettingsRows DefaultClears { get; } = new("Default");
    private ClearSettingsRows TypeClears { get; } = new("DutyType");
    private ClearSettingsRows DutyClears { get; } = new("Duty");
    private ConfirmPrompt RestoreAllPrompt { get; } = new("##RestoreAllDutySettings");

    private DutyCategory[] DutyTypes { get; } = DutyCategories.All.Where(t => t != DutyCategory.FieldOperation && t != DutyCategory.PvP && DutySettings.DutiesOf(t).Any())
                                                                  .ToArray();

    private List<DutyChoice> SelectedTypeDuties { get; set; } = [];
    private bool SelectedTypeIsHighEndOnly { get; set; }

    private DutyCategory? SelectedType => this.SelectedTypeIndex > 0 ? this.DutyTypes[this.SelectedTypeIndex - 1] : null;

    private DutyChoice? SelectedDuty => this.SelectedDutyIndex > 0 ? this.SelectedTypeDuties[this.SelectedDutyIndex - 1] : null;

    #endregion

    #region Drawing

    public void Draw(IReadOnlyList<DropdownOption> group_options, Action save)
    {
        this.DrawTypePicker();
        if (this.SelectedType == null)
        {
            return;
        }

        var type = this.SelectedType.Value;
        using (SettingsSection.Begin(Language.DutyTypeSettings))
        {
            DrawLayer(this.TypeTarget(type), this.TypeGroups, this.TypeClears, group_options, save);
        }

        if (!DutyCategories.HasSpecificDuties(type))
        {
            return;
        }

        this.DrawDutyPicker();
        if (this.SelectedDuty != null)
        {
            var choice = this.SelectedDuty.Value;
            using (SettingsSection.Begin(Language.SpecificDutySettings))
            {
                DrawLayer(choice.Duty == null ? RaidTarget(choice.RaidId ?? 0) : DutyTarget(type, choice.Duty), this.DutyGroups, this.DutyClears, group_options, save);
            }
        }
    }

    public void DrawDefaultClearsAndRestore(IReadOnlyList<DropdownOption> group_options, Action save)
    {
        var defaults = ServiceContext.ConfigService.GetConfig().DutyClearDefaults;
        var target = new DutyLayerTarget("Default", defaults, () => defaults, DutySettings.Defaults(), ClearSettings.BuiltIn, null, null,
            GroupSource.LocationDefault(LocationType.Content), false, false, true, () => ServiceContext.ConfigService.GetConfig().RestoreDefaultDutySettings(), true);

        this.DefaultClears.Draw(target, group_options, save);
        target.DrawRestore(save);
    }

    public void DrawRestoreAll(Action save)
    {
        if (FooterButton.DrawLeft(Language.RestoreAllDutySettings, Language.RestoreAllDutySettingsTooltip))
        {
            this.RestoreAllPrompt.AskToConfirm(Language.RestoreAllDutySettingsQuestion, Language.Restore, () => this.RestoreAll(save));
        }

        this.RestoreAllPrompt.Draw();
    }

    private void DrawTypePicker()
    {
        var names = this.DutyTypes.Select(DutyCategories.Name)
                                  .Prepend(Language.ChooseDutyType);
        if (Dropdown.DrawRow(Language.DutyType, ref this.SelectedTypeIndex, names, PickerWidth, Language.DutyTypeHelp))
        {
            this.SelectType();
        }
    }

    private void DrawDutyPicker()
    {
        var names = this.SelectedTypeDuties.Select(c => c.Name)
                                           .Prepend(Language.ChooseDuty);
        Dropdown.DrawRow(Language.SpecificDuty, ref this.SelectedDutyIndex, names, PickerWidth, Language.SpecificDutyHelp);
    }

    private static void DrawLayer(DutyLayerTarget target, DefaultGroupsRow groups, ClearSettingsRows clears, IReadOnlyList<DropdownOption> group_options, Action save)
    {
        target.DrawToggle(Language.AddPlayers, l => l.AddPlayers, (l, v) => l.AddPlayers = v, target.Inherited.AddPlayers, save);
        target.DrawToggle(Language.AddEncounters, l => l.AddEncounters, (l, v) => l.AddEncounters = v, target.Inherited.AddEncounters, save);
        if (target.CanShowClears)
        {
            target.DrawToggle(Language.ShowClears, l => l.ShowClears, (l, v) => l.ShowClears = v, target.Inherited.ShowClears, save);
        }

        if (target.CanShowDeaths)
        {
            target.DrawToggle(Language.ShowDeaths, l => l.ShowDeaths, (l, v) => l.ShowDeaths = v, target.Inherited.ShowDeaths, save);
        }

        DrawGroups(target, groups, group_options, save);
        clears.Draw(target, group_options, save);
        target.DrawRestore(save);
    }

    private static void DrawGroups(DutyLayerTarget target, DefaultGroupsRow groups, IReadOnlyList<DropdownOption> group_options, Action save)
    {
        var own = target.Layer?.DefaultCategoryIds;
        var groupIds = (own ?? target.Inherited.DefaultGroupIds).ToList();
        groups.Draw(group_options, groupIds, target.GroupSource, Language.DutyDefaultGroupsHelp,
            () => target.Change(l => l.DefaultCategoryIds = groupIds, save),
            () => target.BeginChoice($"{target.Key}_Groups", own == null, l => l.DefaultCategoryIds, l => l.DefaultCategoryIds = null, save));
    }

    #endregion

    #region Actions

    private void SelectType()
    {
        this.SelectedDutyIndex = 0;
        if (this.SelectedType != null)
        {
            var type = this.SelectedType.Value;
            this.SelectedTypeIsHighEndOnly = DutySettings.DutiesOf(type).All(d => d.LocationType == LocationType.HighEndContent);
            this.SelectedTypeDuties = DutySettings.ChoicesOf(type);
        }
    }

    private void RestoreAll(Action save)
    {
        ServiceContext.ConfigService.GetConfig().RestoreAllDutySettings();
        this.SelectedTypeIndex = 0;
        this.SelectType();
        save();
    }

    private static DutySettingsLayer EditLayer<TKey>(Dictionary<TKey, DutySettingsLayer> layers, TKey key) where TKey : notnull
    {
        if (!layers.TryGetValue(key, out var layer))
        {
            layer = new DutySettingsLayer();
            layers[key] = layer;
        }

        return layer;
    }

    #endregion

    #region Loading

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
            DutyCategories.HasClears(type) && !this.SelectedTypeIsHighEndOnly,
            DutyCategories.HasDeaths(type),
            DutyCategories.HasClears(type),
            () => ServiceContext.ConfigService.GetConfig().DutyTypeSettings.Remove(type));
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

    private static DutyLayerTarget DutyTarget(DutyCategory type, Territory duty)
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
            DutyCategories.HasClears(duty.TerritoryId) && duty.LocationType != LocationType.HighEndContent,
            DutyCategories.HasDeaths(type),
            DutyCategories.HasClears(duty.TerritoryId),
            () => ServiceContext.ConfigService.GetConfig().DutySettings.Remove(duty.TerritoryId));
    }

    #endregion
}
