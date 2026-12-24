using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Numerics;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public class MeetingSettingsPage : SettingsScreenBase
{
    #region Properties

    private static string[] HuntTrackingChoices => [Language.None, Language.ATrains, Language.SRanksChoice, Language.Both];

    private static string[] OverworldEncounterChoices => [Language.SocialLists, Language.KnownPlayers];

    private static string[] ActivityEncounterChoices => [Language.None, Language.Party, Language.KnownPlayers, Language.All];

    private static string[] OverworldAreaChoices => [Language.Residences, Language.Cities, Language.All];

    private static string[] FieldOpTrackingChoices => [Language.Never, Language.Party, Language.Events, Language.Instance];

    private DefaultGroupsRow HuntGroups { get; } = new("Hunts");
    private DefaultGroupsRow FateGroups { get; } = new("Fates");
    private TabSelector Tabs { get; } = new("TrackingTabs");
    private DefaultGroupsRow DefaultGroups { get; } = new();
    private DutyLayerSections DutyLayers { get; } = new();
    private PvpSettingsSections PvpSections { get; } = new();

    #endregion

    #region Drawing

    public override void Draw()
    {
        var groupOptions = ServiceContext.GroupService.GetGroups()
                                                      .Select(g => new DropdownOption(g.Id, g.Name))
                                                      .ToList();
        this.Tabs.Draw(
        [
            new TabOption(Language.Overworld, () => this.DrawOverworldTab(groupOptions)),
            new TabOption(Language.Pvp, () => this.PvpSections.Draw(groupOptions)),
            new TabOption(Language.Duties, () => this.DrawDutiesTab(groupOptions)),
            new TabOption(Language.FieldOps, () => this.DrawFieldOpsTab(groupOptions)),
        ]);
    }

    private void DrawDutiesTab(IReadOnlyList<DropdownOption> group_options)
    {
        using (ImRaii.Child("###DutiesContent", new Vector2(-1, -FooterButton.FooterHeight * ImGuiHelpers.GlobalScale), false))
        {
            ImGuiHelpers.ScaledDummy(1f);
            using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
            {
                PanelText.Wrapped(Language.DutySettingsExplanation);
            }

            using (SettingsSection.Begin(Language.DefaultDutySettings))
            {
                this.DrawDefaultDutySettings(this.Config.Content, group_options);
                this.DutyLayers.DrawDefaultClearsAndRestore(group_options, this.SaveTracking);
            }

            this.DutyLayers.Draw(group_options, this.SaveTracking);
        }

        this.DutyLayers.DrawRestoreAll(this.SaveTracking);
    }

    private void DrawDefaultDutySettings(LocationTrackingConfig location_tracking, IReadOnlyList<DropdownOption> group_options)
    {
        ImGuiHelpers.ScaledDummy(1f);
        var addPlayers = location_tracking.AddPlayers;
        if (SettingControls.ToggleRow(Language.AddPlayers, ref addPlayers))
        {
            location_tracking.AddPlayers = addPlayers;
            this.SaveTracking();
        }

        var addEncounters = location_tracking.AddEncounters;
        if (SettingControls.ToggleRow(Language.AddEncounters, ref addEncounters))
        {
            location_tracking.AddEncounters = addEncounters;
            this.SaveTracking();
        }

        var showClears = location_tracking.ShowClears;
        if (SettingControls.ToggleRow(Language.ShowClears, ref showClears))
        {
            location_tracking.ShowClears = showClears;
            this.SaveTracking();
        }

        var showDeaths = location_tracking.ShowDeaths;
        if (SettingControls.ToggleRow(Language.ShowDeaths, ref showDeaths))
        {
            location_tracking.ShowDeaths = showDeaths;
            this.SaveTracking();
        }

        this.DefaultGroups.Draw(group_options, location_tracking.DefaultCategoryIds, GroupSource.LocationDefault(LocationType.Content), Language.DefaultGroupsHelp, this.SaveTracking);
    }

    private void DrawFieldOpsTab(IReadOnlyList<DropdownOption> group_options)
    {
        var fieldOps = this.Config.FieldOps;
        ImGuiHelpers.ScaledDummy(1f);
        var tracking = fieldOps.Tracking;
        if (SettingControls.EnumPillRow(Language.AddPlayers, ref tracking, FieldOpTrackingChoices, Language.FieldOpTrackingHelp))
        {
            fieldOps.Tracking = tracking;
            this.SaveTracking();
        }

        var trackCriticalEngagements = fieldOps.TrackCriticalEngagements;
        if (SettingControls.ToggleRow(Language.TrackCriticalEngagements, ref trackCriticalEngagements))
        {
            fieldOps.TrackCriticalEngagements = trackCriticalEngagements;
            this.SaveTracking();
        }

        var trackNotoriousMonsters = fieldOps.TrackNotoriousMonsters;
        if (SettingControls.ToggleRow(Language.TrackNotoriousMonsters, ref trackNotoriousMonsters))
        {
            fieldOps.TrackNotoriousMonsters = trackNotoriousMonsters;
            this.SaveTracking();
        }

        var showDeaths = fieldOps.ShowDeaths;
        if (SettingControls.ToggleRow(Language.ShowDeaths, ref showDeaths))
        {
            fieldOps.ShowDeaths = showDeaths;
            this.SaveTracking();
        }

        this.DefaultGroups.Draw(group_options, fieldOps.DefaultGroupIds, GroupSource.FieldOpsDefault, Language.DefaultGroupsHelp, this.SaveTracking);
    }

    private void DrawOverworldTab(IReadOnlyList<DropdownOption> group_options)
    {
        ImGuiHelpers.ScaledDummy(1f);
        this.DrawHuntSettings(group_options);
        this.DrawFateSettings(group_options);
        this.DrawInteractionSettings();
        this.DrawPassersbySettings(group_options);
    }

    private void DrawHuntSettings(IReadOnlyList<DropdownOption> group_options)
    {
        using (SettingsSection.Begin(Language.Hunts))
        {
            var hunts = this.Config.TrackHunts;
            if (SettingControls.EnumPillRow(Language.TrackHunts, ref hunts, HuntTrackingChoices, Language.TrackHuntsHelp))
            {
                this.Config.TrackHunts = hunts;
                this.SaveTracking();
            }

            var huntEncounters = this.Config.HuntEncounters;
            if (SettingControls.EnumPillRow(Language.HuntEncounters, ref huntEncounters, ActivityEncounterChoices, Language.HuntEncountersHelp))
            {
                this.Config.HuntEncounters = huntEncounters;
                this.SaveTracking();
            }

            this.HuntGroups.Draw(group_options, this.Config.HuntDefaultGroupIds, GroupSource.HuntDefault, Language.DefaultGroupsHelp, this.SaveTracking);
        }
    }

    private void DrawFateSettings(IReadOnlyList<DropdownOption> group_options)
    {
        using (SettingsSection.Begin(Language.Fates))
        {
            var fateEncounters = this.Config.FateEncounters;
            if (SettingControls.EnumPillRow(Language.HuntEncounters, ref fateEncounters, ActivityEncounterChoices, Language.FateEncountersHelp))
            {
                this.Config.FateEncounters = fateEncounters;
                this.SaveTracking();
            }

            var showFates = this.Config.ShowFatesInEncounters;
            if (SettingControls.ToggleRow(Language.ShowInEncounters, ref showFates, "Fates", Language.ShowFatesInEncountersHelp))
            {
                this.Config.ShowFatesInEncounters = showFates;
                this.SaveTracking();
            }

            this.FateGroups.Draw(group_options, this.Config.FateDefaultGroupIds, GroupSource.FateDefault, Language.DefaultGroupsHelp, this.SaveTracking);
        }
    }

    private void DrawInteractionSettings()
    {
        using (SettingsSection.Begin(Language.Interactions))
        {
            var saveEmotes = this.Config.SaveEmotes;
            if (SettingControls.ToggleRow(Language.SaveEmotes, ref saveEmotes))
            {
                this.Config.SaveEmotes = saveEmotes;
                this.SaveTracking();
            }

            if (this.Config.SaveEmotes)
            {
                var groupInteractions = this.Config.GroupInteractions;
                if (SettingControls.ToggleRow(Language.GroupInteractions, ref groupInteractions))
                {
                    this.Config.GroupInteractions = groupInteractions;
                    this.SaveTracking();
                }

                var saveAll = this.Config.SaveAllInteractions;
                if (SettingControls.ToggleRow(Language.SaveAllInteractions, ref saveAll))
                {
                    this.Config.SaveAllInteractions = saveAll;
                    this.SaveTracking();
                }
            }
        }
    }

    private void DrawPassersbySettings(IReadOnlyList<DropdownOption> group_options)
    {
        using (SettingsSection.Begin(Language.Passersby))
        {
            var trackPassersby = this.Config.TrackPassersby;
            if (SettingControls.ToggleRow(Language.TrackPassersby, ref trackPassersby))
            {
                this.Config.TrackPassersby = trackPassersby;
                this.SaveTracking();
            }

            if (this.Config.TrackPassersby)
            {
                var encounters = this.Config.OverworldEncounters;
                if (SettingControls.EnumPillRow(Language.OverworldEncounters, ref encounters, OverworldEncounterChoices, Language.OverworldEncountersHelp))
                {
                    this.Config.OverworldEncounters = encounters;
                    this.SaveTracking();
                }

                var proximity = this.Config.OverworldProximity;
                if (SettingControls.PillRow(Language.OverworldProximity, ref proximity, OverworldProximity.Labels, Language.OverworldProximityHelp))
                {
                    this.Config.OverworldProximity = proximity;
                    this.SaveTracking();
                }

                var areas = this.Config.OverworldAreas;
                if (SettingControls.EnumPillRow(Language.OverworldAreas, ref areas, OverworldAreaChoices, Language.OverworldAreasHelp))
                {
                    this.Config.OverworldAreas = areas;
                    this.SaveTracking();
                }

                var saveEmpty = this.Config.SaveEmptyZones;
                if (SettingControls.ToggleRow(Language.SaveEmptyZones, ref saveEmpty))
                {
                    this.Config.SaveEmptyZones = saveEmpty;
                    this.SaveTracking();
                    if (!saveEmpty)
                    {
                        Task.Run(() => SafeAction.Run(EncounterService.DeleteEmptyVisits, "Failed to delete empty zone visits."));
                    }
                }

                this.DefaultGroups.Draw(group_options, this.Config.Overworld.DefaultCategoryIds, GroupSource.LocationDefault(LocationType.Overworld), Language.DefaultGroupsHelp, this.SaveTracking);
            }
        }
    }

    #endregion

    #region Actions

    private void SaveTracking()
    {
        DutySettings.Prune();
        ServiceContext.ConfigService.SaveConfig(this.Config);
    }

    #endregion
}
