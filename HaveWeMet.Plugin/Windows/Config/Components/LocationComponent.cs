using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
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

    private const int ProximityComboWidth = 120;
    private const int AllPlayersDelaySeconds = 10;
    private const float OverworldWarningSpacing = 6f;
    private const float RowJoinSpacing = 1f;
    private const string OverworldWarningTitle = "WARNING!";
    private const string OverworldWarning = "Passersby can get VERY noisy by clicking just one or two of these settings. I STRONGLY advise leaving the passerby defaults ALONE. The only one I would switch is Encounters to Social Lists, or None.";
    private const string HuntsHeading = "Hunts";
    private const string FatesHeading = "FATEs";
    private const string PassersbyHeading = "Passersby";
    private static readonly string[] HuntTrackingChoices = ["None", "A Trains", "S Ranks", "Both"];
    private const string AllPlayersQuestion = "Save everyone you pass?";
    private const string AllPlayersWarning = "You probably pass by over a thousand new people a day in the overworld. There is almost no reason to record every one of them, because you have never really met them. I can't stop you from turning this on, but I advise against it. Make sure you understand what you're doing before clicking OK.";
    private const string AllPlayersConfirmLabel = "OK";
    private static readonly string[] OverworldEncounterChoices = ["None", "Social Lists", "Known Players", "All"];
    private static readonly string[] ActivityEncounterChoices = ["None", "Party", "Known Players", "All"];
    private static readonly string[] OverworldZoneChoices = ["All Zones", "All but Cities", "Housing wards only"];
    private readonly DefaultGroupsRow HuntGroups = new("Hunts");
    private readonly DefaultGroupsRow FateGroups = new("Fates");
    private readonly ConfirmPrompt AllPlayersPrompt = new("##OverworldAllPlayersPrompt");
    private static readonly string[] OverworldSeenChoices = ["None", "Separate", "Combined", "Both"];
    private readonly PillTabs Tabs = new("TrackingTabs");
    private readonly DefaultGroupsRow DefaultGroups = new();
    private readonly DutyLayerSections DutyLayers = new();
    private readonly PvpSettingsSections PvpSections = new();

    public override void Draw()
    {
        AllPlayersPrompt.Draw();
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
        if (locationType == LocationType.Overworld)
        {
            DrawOverworldTab(trackingLocationConfig, groupOptions);
            return;
        }

        DrawAddCheckboxes(trackingLocationConfig);
        if (ReferenceEquals(trackingLocationConfig, Config.Content))
            DrawShowClearsCheckbox(trackingLocationConfig);

        DrawShowDeathsCheckbox(trackingLocationConfig);
        DrawDefaultGroups(trackingLocationConfig, locationType, groupOptions);
    }

    private void DrawDefaultGroups(TrackingLocationConfig trackingLocationConfig, LocationType locationType, IReadOnlyList<Helper.CheckOption> groupOptions)
    {
        var source = GroupSource.LocationDefault(locationType);
        DefaultGroups.Draw(groupOptions, trackingLocationConfig.DefaultCategoryIds, source, DefaultGroupsHelp, SaveTracking);
    }

    private void DrawAddCheckboxes(TrackingLocationConfig trackingLocationConfig)
    {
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
    }

    private void DrawOverworldTab(TrackingLocationConfig trackingLocationConfig, IReadOnlyList<Helper.CheckOption> groupOptions)
    {
        using (SettingsSection.Begin(HuntsHeading))
            DrawHunts(groupOptions);

        using (SettingsSection.Begin(FatesHeading))
            DrawFates(groupOptions);

        DrawOverworldWarning();
        using var section = SettingsSection.Begin(PassersbyHeading);
        if (!DrawTrackPassersby())
            return;

        DrawOverworldEncounters();
        DrawMeetingDistance();
        DrawPlaceLimits();
        DrawSaveEmptyZones();
        DrawSeenMode();
        DrawDefaultGroups(trackingLocationConfig, LocationType.Overworld, groupOptions);
        DrawHideWarning();
    }

    private void DrawHunts(IReadOnlyList<Helper.CheckOption> groupOptions)
    {
        var hunts = Config.TrackHunts;
        if (Helper.DrawEnumPillRow(SettingHelp.TrackHuntsLabel, ref hunts, HuntTrackingChoices, SettingHelp.TrackHuntsHelp))
        {
            Config.TrackHunts = hunts;
            SaveTracking();
        }

        var huntEncounters = Config.HuntEncounters;
        if (Helper.DrawEnumPillRow(SettingHelp.HuntEncountersLabel, ref huntEncounters, ActivityEncounterChoices, SettingHelp.HuntEncountersHelp))
        {
            Config.HuntEncounters = huntEncounters;
            SaveTracking();
        }

        var showHunts = Config.ShowHuntsInEncounters;
        if (Helper.Checkbox(SettingHelp.ShowInEncountersLabel, "Hunts", ref showHunts, true, SettingHelp.ShowHuntsInEncountersHelp))
        {
            Config.ShowHuntsInEncounters = showHunts;
            SaveTracking();
        }

        HuntGroups.Draw(groupOptions, Config.HuntDefaultGroupIds, GroupSource.HuntDefault, DefaultGroupsHelp, SaveTracking);
    }

    private void DrawFates(IReadOnlyList<Helper.CheckOption> groupOptions)
    {
        var fateEncounters = Config.FateEncounters;
        if (Helper.DrawEnumPillRow(SettingHelp.HuntEncountersLabel, ref fateEncounters, ActivityEncounterChoices, SettingHelp.FateEncountersHelp))
        {
            Config.FateEncounters = fateEncounters;
            SaveTracking();
        }

        var showFates = Config.ShowFatesInEncounters;
        if (Helper.Checkbox(SettingHelp.ShowInEncountersLabel, "Fates", ref showFates, true, SettingHelp.ShowFatesInEncountersHelp))
        {
            Config.ShowFatesInEncounters = showFates;
            SaveTracking();
        }

        FateGroups.Draw(groupOptions, Config.FateDefaultGroupIds, GroupSource.FateDefault, DefaultGroupsHelp, SaveTracking);
    }

    private void DrawOverworldWarning()
    {
        if (Config.HideOverworldWarning)
            return;

        ImGuiHelpers.ScaledDummy(OverworldWarningSpacing);
        WarningBox.Draw(OverworldWarningTitle, OverworldWarning);
        ImGuiHelpers.ScaledDummy(OverworldWarningSpacing);
    }

    private bool DrawTrackPassersby()
    {
        var passersby = Config.TrackPassersby;
        if (Helper.Checkbox(SettingHelp.TrackPassersbyLabel, ref passersby))
        {
            Config.TrackPassersby = passersby;
            SaveTracking();
        }

        return Config.TrackPassersby;
    }

    private void DrawSaveEmptyZones()
    {
        var saveEmpty = Config.SaveEmptyZones;
        if (!Helper.Checkbox(SettingHelp.SaveEmptyZonesLabel, ref saveEmpty))
            return;

        Config.SaveEmptyZones = saveEmpty;
        SaveTracking();
        if (!saveEmpty)
            Task.Run(EncounterService.DeleteEmptyVisits);
    }

    private void DrawHideWarning()
    {
        var hideWarning = Config.HideOverworldWarning;
        if (Helper.Checkbox(SettingHelp.HideOverworldWarningLabel, ref hideWarning))
        {
            Config.HideOverworldWarning = hideWarning;
            SaveTracking();
        }
    }

    private void DrawOverworldEncounters()
    {
        var encounters = Config.OverworldEncounters;
        if (Helper.DrawEnumPillRow(SettingHelp.OverworldEncountersLabel, ref encounters, OverworldEncounterChoices, SettingHelp.OverworldEncountersHelp))
            ChooseOverworldEncounters(encounters);
    }

    private void DrawPlaceLimits()
    {
        ImGuiHelpers.ScaledDummy(RowJoinSpacing);
        var zones = Config.OverworldZones;
        if (Helper.DrawEnumPillRow(SettingHelp.OverworldZonesLabel, ref zones, OverworldZoneChoices, SettingHelp.OverworldZonesHelp))
        {
            Config.OverworldZones = zones;
            SaveTracking();
        }
    }

    private void ChooseOverworldEncounters(OverworldEncounters encounters)
    {
        if (encounters != OverworldEncounters.All)
        {
            SetOverworldEncounters(encounters);
            return;
        }

        AllPlayersPrompt.AskWithNote(
            AllPlayersQuestion,
            AllPlayersWarning,
            new PromptChoice(AllPlayersConfirmLabel, () => SetOverworldEncounters(OverworldEncounters.All), AllPlayersDelaySeconds),
            new PromptChoice(Language.Cancel, () => { }));
    }

    private void SetOverworldEncounters(OverworldEncounters encounters)
    {
        Config.OverworldEncounters = encounters;
        SaveTracking();
    }

    private void DrawMeetingDistance()
    {
        var proximity = Config.OverworldProximity;
        if (Helper.Combo(SettingHelp.OverworldProximityLabel, "OverworldProximity", ref proximity, OverworldProximity.Labels, ProximityComboWidth, SettingHelp.OverworldProximityHelp, padding: false))
        {
            Config.OverworldProximity = proximity;
            SaveTracking();
        }
    }

    private void DrawSeenMode()
    {
        var seenMode = Config.OverworldSeenMode;
        if (Helper.DrawEnumPillRow(SettingHelp.OverworldSeenModeLabel, ref seenMode, OverworldSeenChoices, SettingHelp.OverworldSeenModeHelp))
        {
            Config.OverworldSeenMode = seenMode;
            SaveTracking();
        }
    }

    private static List<Helper.CheckOption> BuildGroupOptions() =>
        ServiceContext.CategoryService.GetCategories()
            .Select(category => new Helper.CheckOption(category.Id, category.Name))
            .ToList();
}
