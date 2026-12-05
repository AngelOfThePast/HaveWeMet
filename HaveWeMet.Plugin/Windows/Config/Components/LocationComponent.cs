using System.Collections.Generic;
using System.Linq;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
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

    private static readonly string[] FieldOpsTodos =
    [
        "Add players met in Field Ops",
        "Add encounters from Field Ops",
        "Default group for Field Ops players",
        "Track clears",
    ];

    private readonly PillTabs Tabs = new("TrackingTabs");

    public override void Draw()
    {
        var categoryNames = ServiceContext.CategoryService.GetCategoryNames();

        Tabs.Draw(
        [
            new PillTab(Language.Overworld, () => DrawLocationTab(Config.Overworld, categoryNames)),
            new PillTab(DutiesTabLabel, () => DrawLocationTab(Config.Content, categoryNames)),
            new PillTab(Language.HighEndContent, () => DrawLocationTab(Config.HighEndContent, categoryNames)),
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

    private void DrawLocationTab(TrackingLocationConfig trackingLocationConfig, IReadOnlyCollection<string> categoryNames)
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

        var disableCategoryBox = categoryNames.Count == 1;
        using (ImRaii.Disabled(disableCategoryBox))
        {
            var selectedCategoryIndex = 0;
            var categoryName = ServiceContext.CategoryService.GetCategory(trackingLocationConfig.DefaultCategoryId)?.Name;
            if (!string.IsNullOrEmpty(categoryName))
                selectedCategoryIndex = categoryNames.ToList().IndexOf(categoryName);

            if (Helper.Combo(Language.DefaultCategory, ref selectedCategoryIndex, categoryNames))
            {
                var category = ServiceContext.CategoryService.GetCategoryByName(categoryNames.ElementAt(selectedCategoryIndex));
                if (category?.Id != null)
                {
                    trackingLocationConfig.DefaultCategoryId = category.Id;
                    ServiceContext.ConfigService.SaveConfig(Config);
                }
                else if (selectedCategoryIndex == 0)
                {
                    trackingLocationConfig.DefaultCategoryId = 0;
                    ServiceContext.ConfigService.SaveConfig(Config);
                }
            }
        }
    }
}
