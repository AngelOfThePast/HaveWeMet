using System.Collections.Generic;
using System.Linq;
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
    private const string FieldOpsTabLabel = "Field Ops";
    private const string FieldOpsTodoHeading = "To do";
    private const string DefaultGroupsHelp = "The groups new players from this source are placed in.";

    private static readonly string[] FieldOpsTodos =
    [
        "Add players met in Field Ops",
        "Add encounters from Field Ops",
        "Default group for Field Ops players",
        "Track clears",
    ];

    private readonly PillTabs Tabs = new("TrackingTabs");
    private readonly DefaultGroupsRow DefaultGroups = new();

    public override void Draw()
    {
        var groupOptions = BuildGroupOptions();

        Tabs.Draw(
        [
            new PillTab(Language.Overworld, () => DrawLocationTab(Config.Overworld, LocationType.Overworld, groupOptions)),
            new PillTab(DutiesTabLabel, () => DrawLocationTab(Config.Content, LocationType.Content, groupOptions)),
            new PillTab(Language.HighEndContent, () => DrawLocationTab(Config.HighEndContent, LocationType.HighEndContent, groupOptions)),
            new PillTab(FieldOpsTabLabel, DrawFieldOpsTab),
        ]);
    }

    private const string TrackClearsLabel = SettingHelp.TrackClears;

    private static void DrawFieldOpsTab()
    {
        ImGui.TextDisabled(FieldOpsTodoHeading);
        foreach (var todo in FieldOpsTodos)
            ImGui.BulletText(todo);
    }

    private void DrawTrackClearsCheckbox(TrackingLocationConfig trackingLocationConfig)
    {
        var trackClears = trackingLocationConfig.TrackClears;
        if (!Helper.Checkbox(TrackClearsLabel, ref trackClears))
            return;

        trackingLocationConfig.TrackClears = trackClears;
        ServiceContext.ConfigService.SaveConfig(Config);
    }

    private void DrawTrackDeathsCheckbox(TrackingLocationConfig trackingLocationConfig)
    {
        var trackDeaths = trackingLocationConfig.TrackDeaths;
        if (!Helper.Checkbox(SettingHelp.TrackDeaths, ref trackDeaths))
            return;

        trackingLocationConfig.TrackDeaths = trackDeaths;
        ServiceContext.ConfigService.SaveConfig(Config);
    }

    private void DrawLocationTab(TrackingLocationConfig trackingLocationConfig, LocationType locationType, IReadOnlyList<Helper.CheckOption> groupOptions)
    {
        ImGuiHelpers.ScaledDummy(1f);
        var addPlayers = trackingLocationConfig.AddPlayers;
        if (Helper.Checkbox(Language.AddPlayers, ref addPlayers))
        {
            trackingLocationConfig.AddPlayers = addPlayers;
            ServiceContext.ConfigService.SaveConfig(Config);
        }

        var addEncounters = trackingLocationConfig.AddEncounters;
        if (Helper.Checkbox(Language.AddEncounters, ref addEncounters))
        {
            trackingLocationConfig.AddEncounters = addEncounters;
            ServiceContext.ConfigService.SaveConfig(Config);
        }

        if (ReferenceEquals(trackingLocationConfig, Config.Content))
            DrawTrackClearsCheckbox(trackingLocationConfig);

        if (locationType != LocationType.Overworld)
            DrawTrackDeathsCheckbox(trackingLocationConfig);

        var source = GroupSource.LocationDefault(locationType);
        DefaultGroups.Draw(groupOptions, trackingLocationConfig.DefaultCategoryIds, source, DefaultGroupsHelp, () => ServiceContext.ConfigService.SaveConfig(Config));
    }

    private static List<Helper.CheckOption> BuildGroupOptions() =>
        ServiceContext.CategoryService.GetCategories()
            .Select(category => new Helper.CheckOption(category.Id, category.Name))
            .ToList();
}
