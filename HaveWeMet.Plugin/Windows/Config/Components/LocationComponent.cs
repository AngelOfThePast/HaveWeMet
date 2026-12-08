using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using HaveWeMet.Data;
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Resource;
using HaveWeMet.Windows.Components;

namespace HaveWeMet.Windows.Config.Components;

public class LocationComponent : ConfigViewComponent
{
    private const string DutiesTabLabel = "Duties";
    private const string PvpTabLabel = "PvP";
    private const string FieldOpsTabLabel = "Field Ops";
    private const string DefaultGroupsHelp = "The groups new players from this source are placed in.";
    private const string DefaultDutyHeading = "Default Duty Settings";
    private const string DutySettingsExplanation = "Duties use the default duty settings. A duty type can have its own settings, and a single duty can have its own on top of that. The most specific one wins: a duty's own setting, then its duty type's, then the defaults. A setting that ends up matching what it would inherit goes back to the default.";

    private readonly PillTabs Tabs = new("TrackingTabs");
    private readonly DefaultGroupsRow DefaultGroups = new();
    private readonly DutyLayerSections DutyLayers = new();
    private readonly PvpSettingsSections PvpSections = new();

    public override void Draw()
    {
        var groupOptions = BuildGroupOptions();

        Tabs.Draw(
        [
            new PillTab(Language.Overworld, () => DrawLocationTab(Config.Overworld, LocationType.Overworld, groupOptions)),
            new PillTab(PvpTabLabel, () => PvpSections.Draw(groupOptions)),
            new PillTab(DutiesTabLabel, () => DrawDutiesTab(groupOptions)),
            new PillTab(FieldOpsTabLabel, () => DrawFieldOpsTab(Config.FieldOps, groupOptions)),
        ]);
    }

    private void DrawDutiesTab(IReadOnlyList<Helper.CheckOption> groupOptions)
    {
        using (ImRaii.Child("###DutiesContent", new Vector2(-1, -Helper.FooterHeight * ImGuiHelpers.GlobalScale), false))
            DrawDutySettings(groupOptions);

        DutyLayers.DrawRestoreAll(SaveTracking);
    }

    private void DrawDutySettings(IReadOnlyList<Helper.CheckOption> groupOptions)
    {
        ImGuiHelpers.ScaledDummy(1f);
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
            Helper.TextWrapped(DutySettingsExplanation);

        using (SettingsSection.Begin(DefaultDutyHeading))
        {
            DrawLocationTab(Config.Content, LocationType.Content, groupOptions);
            DutyLayers.DrawDefaultClearsAndRestore(groupOptions, SaveTracking);
        }

        DutyLayers.Draw(groupOptions, SaveTracking);
    }

    private void SaveTracking()
    {
        DutySettings.Prune();
        ServiceContext.ConfigService.SaveConfig(Config);
    }

    private const string ShowClearsLabel = SettingHelp.ShowClears;

    private static readonly string[] FieldOpTrackingChoices = ["Never", "Party", "Events", "Instance"];

    private void DrawFieldOpsTab(FieldOpTrackingConfig fieldOps, IReadOnlyList<Helper.CheckOption> groupOptions)
    {
        ImGuiHelpers.ScaledDummy(1f);
        var tracking = fieldOps.Tracking;
        if (Helper.DrawEnumPillRow(Language.AddPlayers, ref tracking, FieldOpTrackingChoices, SettingHelp.FieldOpTrackingHelp))
            SaveConfig(() => fieldOps.Tracking = tracking);

        var trackCriticalEngagements = fieldOps.TrackCriticalEngagements;
        if (Helper.Checkbox(SettingHelp.TrackCriticalEngagements, ref trackCriticalEngagements))
            SaveConfig(() => fieldOps.TrackCriticalEngagements = trackCriticalEngagements);

        var trackNotoriousMonsters = fieldOps.TrackNotoriousMonsters;
        if (Helper.Checkbox(SettingHelp.TrackNotoriousMonsters, ref trackNotoriousMonsters))
            SaveConfig(() => fieldOps.TrackNotoriousMonsters = trackNotoriousMonsters);

        var showDeaths = fieldOps.ShowDeaths;
        if (Helper.Checkbox(SettingHelp.ShowDeaths, ref showDeaths))
            SaveConfig(() => fieldOps.ShowDeaths = showDeaths);

        DefaultGroups.Draw(groupOptions, fieldOps.DefaultGroupIds, GroupSource.FieldOpsDefault, DefaultGroupsHelp, SaveTracking);
    }

    private void SaveConfig(System.Action change)
    {
        change();
        ServiceContext.ConfigService.SaveConfig(Config);
    }

    private void DrawShowClearsCheckbox(TrackingLocationConfig trackingLocationConfig)
    {
        var showClears = trackingLocationConfig.ShowClears;
        if (!Helper.Checkbox(ShowClearsLabel, ref showClears))
            return;

        trackingLocationConfig.ShowClears = showClears;
        SaveTracking();
    }

    private void DrawShowDeathsCheckbox(TrackingLocationConfig trackingLocationConfig)
    {
        var showDeaths = trackingLocationConfig.ShowDeaths;
        if (!Helper.Checkbox(SettingHelp.ShowDeaths, ref showDeaths))
            return;

        trackingLocationConfig.ShowDeaths = showDeaths;
        SaveTracking();
    }

    private void DrawLocationTab(TrackingLocationConfig trackingLocationConfig, LocationType locationType, IReadOnlyList<Helper.CheckOption> groupOptions)
    {
        ImGuiHelpers.ScaledDummy(1f);
        var addPlayers = trackingLocationConfig.AddPlayers;
        if (Helper.Checkbox(Language.AddPlayers, ref addPlayers))
        {
            trackingLocationConfig.AddPlayers = addPlayers;
            SaveTracking();
        }

        var addEncounters = trackingLocationConfig.AddEncounters;
        if (Helper.Checkbox(Language.AddEncounters, ref addEncounters))
        {
            trackingLocationConfig.AddEncounters = addEncounters;
            SaveTracking();
        }

        if (ReferenceEquals(trackingLocationConfig, Config.Content))
            DrawShowClearsCheckbox(trackingLocationConfig);

        if (locationType != LocationType.Overworld)
            DrawShowDeathsCheckbox(trackingLocationConfig);

        var source = GroupSource.LocationDefault(locationType);
        DefaultGroups.Draw(groupOptions, trackingLocationConfig.DefaultCategoryIds, source, DefaultGroupsHelp, SaveTracking);
    }

    private static List<Helper.CheckOption> BuildGroupOptions() =>
        ServiceContext.CategoryService.GetCategories()
            .Select(category => new Helper.CheckOption(category.Id, category.Name))
            .ToList();
}
