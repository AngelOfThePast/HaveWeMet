using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;
using System.Numerics;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;

namespace HaveWeMet;

public class WhatCountsAsMeetingComponent : ConfigViewComponent
{
    #region Fields

    private const string DutiesTabLabel = "Duties";
    private const string PvpTabLabel = "PvP";
    private const string FieldOpsTabLabel = "Field Ops";
    private const string DefaultGroupsHelp = "The groups new players from this source are placed in.";
    private const string DefaultDutyHeading = "Default Duty Settings";
    private const string DutySettingsExplanation = "Duties use the default duty settings. A duty type can have its own settings, and a single duty can have its own on top of that. The most specific one wins: a duty's own setting, then its duty type's, then the defaults. A setting that ends up matching what it would inherit goes back to the default.";
    private const string HuntsHeading = "Hunts";
    private const string FatesHeading = "FATEs";
    private const string PassersbyHeading = "Passersby";
    private const string InteractionsHeading = "Interactions";
    private static readonly string[] HuntTrackingChoices = ["None", "A Trains", "S Ranks", "Both"];
    private static readonly string[] OverworldEncounterChoices = ["Social Lists", "Known Players"];
    private static readonly string[] ActivityEncounterChoices = ["None", "Party", "Known Players", "All"];
    private static readonly string[] OverworldAreaChoices = ["Residences", "Cities", "All"];
    private readonly DefaultGroupsRow HuntGroups = new("Hunts");
    private readonly DefaultGroupsRow FateGroups = new("Fates");
    private readonly PillTabs Tabs = new("TrackingTabs");
    private readonly DefaultGroupsRow DefaultGroups = new();
    private readonly DutyLayerSections DutyLayers = new();
    private readonly PvpSettingsSections PvpSections = new();
    private const string ShowClearsLabel = SettingHelp.ShowClears;
    private static readonly string[] FieldOpTrackingChoices = ["Never", "Party", "Events", "Instance"];

    #endregion

    #region Methods

    public override void Draw()
    {
        var groupOptions = ServiceContext.CategoryService.GetCategories()
                        .Select(c => new Helper.CheckOption(c.Id, c.Name))
                        .ToList();

        this.Tabs.Draw(
        [
            new PillTab(Language.Overworld, () => this.DrawLocationTab(this.Config.Overworld, LocationType.Overworld, groupOptions)),
            new PillTab(PvpTabLabel, () => this.PvpSections.Draw(groupOptions)),
            new PillTab(DutiesTabLabel, () => this.DrawDutiesTab(groupOptions)),
            new PillTab(FieldOpsTabLabel, () => this.DrawFieldOpsTab(this.Config.FieldOps, groupOptions)),
        ]);
    }

    private void DrawDutiesTab(IReadOnlyList<Helper.CheckOption> group_options)
    {
        using (ImRaii.Child("###DutiesContent", new Vector2(-1, -Helper.FooterHeight * ImGuiHelpers.GlobalScale), false))
        {
            ImGuiHelpers.ScaledDummy(1f);
            using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
            {
                Helper.TextWrapped(DutySettingsExplanation);
            }

            using (SettingsSection.Begin(DefaultDutyHeading))
            {
                this.DrawLocationTab(this.Config.Content, LocationType.Content, group_options);
                this.DutyLayers.DrawDefaultClearsAndRestore(group_options, this.SaveTracking);
            }

            this.DutyLayers.Draw(group_options, this.SaveTracking);
        }

        this.DutyLayers.DrawRestoreAll(this.SaveTracking);
    }

    private void SaveTracking()
    {
        DutySettings.Prune();
        ServiceContext.ConfigService.SaveConfig(this.Config);
    }

    private void DrawFieldOpsTab(FieldOpTrackingConfig field_ops, IReadOnlyList<Helper.CheckOption> group_options)
    {
        ImGuiHelpers.ScaledDummy(1f);
        var tracking = field_ops.Tracking;
        if (Helper.DrawEnumPillRow(Language.AddPlayers, ref tracking, FieldOpTrackingChoices, SettingHelp.FieldOpTrackingHelp))
        {
            this.SaveConfig(() => field_ops.Tracking = tracking);
        }

        var trackCriticalEngagements = field_ops.TrackCriticalEngagements;
        if (Helper.Checkbox(SettingHelp.TrackCriticalEngagements, ref trackCriticalEngagements))
        {
            this.SaveConfig(() => field_ops.TrackCriticalEngagements = trackCriticalEngagements);
        }

        var trackNotoriousMonsters = field_ops.TrackNotoriousMonsters;
        if (Helper.Checkbox(SettingHelp.TrackNotoriousMonsters, ref trackNotoriousMonsters))
        {
            this.SaveConfig(() => field_ops.TrackNotoriousMonsters = trackNotoriousMonsters);
        }

        var showDeaths = field_ops.ShowDeaths;
        if (Helper.Checkbox(SettingHelp.ShowDeaths, ref showDeaths))
        {
            this.SaveConfig(() => field_ops.ShowDeaths = showDeaths);
        }

        this.DefaultGroups.Draw(group_options, field_ops.DefaultGroupIds, GroupSource.FieldOpsDefault, DefaultGroupsHelp, this.SaveTracking);
    }

    private void SaveConfig(System.Action change)
    {
        change();
        ServiceContext.ConfigService.SaveConfig(this.Config);
    }

    private void DrawLocationTab(TrackingLocationConfig tracking_location_config, LocationType location_type, IReadOnlyList<Helper.CheckOption> group_options)
    {
        ImGuiHelpers.ScaledDummy(1f);
        if (location_type == LocationType.Overworld)
        {
            this.DrawOverworldTab(tracking_location_config, group_options);
            return;
        }

        var addPlayers = tracking_location_config.AddPlayers;
        if (Helper.Checkbox(Language.AddPlayers, ref addPlayers))
        {
            tracking_location_config.AddPlayers = addPlayers;
            this.SaveTracking();
        }

        var addEncounters = tracking_location_config.AddEncounters;
        if (Helper.Checkbox(Language.AddEncounters, ref addEncounters))
        {
            tracking_location_config.AddEncounters = addEncounters;
            this.SaveTracking();
        }

        if (ReferenceEquals(tracking_location_config, this.Config.Content))
        {
            var showClears = tracking_location_config.ShowClears;
            if (Helper.Checkbox(ShowClearsLabel, ref showClears))
            {
                tracking_location_config.ShowClears = showClears;
                this.SaveTracking();
            }
        }

        var showDeaths = tracking_location_config.ShowDeaths;
        if (Helper.Checkbox(SettingHelp.ShowDeaths, ref showDeaths))
        {
            tracking_location_config.ShowDeaths = showDeaths;
            this.SaveTracking();
        }

        this.DrawDefaultGroups(tracking_location_config, location_type, group_options);
    }

    private void DrawDefaultGroups(TrackingLocationConfig tracking_location_config, LocationType location_type, IReadOnlyList<Helper.CheckOption> group_options)
    {
        var source = GroupSource.LocationDefault(location_type);
        this.DefaultGroups.Draw(group_options, tracking_location_config.DefaultCategoryIds, source, DefaultGroupsHelp, this.SaveTracking);
    }

    private void DrawOverworldTab(TrackingLocationConfig tracking_location_config, IReadOnlyList<Helper.CheckOption> group_options)
    {
        using (SettingsSection.Begin(HuntsHeading))
        {
            var hunts = this.Config.TrackHunts;
            if (Helper.DrawEnumPillRow(SettingHelp.TrackHuntsLabel, ref hunts, HuntTrackingChoices, SettingHelp.TrackHuntsHelp))
            {
                this.Config.TrackHunts = hunts;
                this.SaveTracking();
            }

            var huntEncounters = this.Config.HuntEncounters;
            if (Helper.DrawEnumPillRow(SettingHelp.HuntEncountersLabel, ref huntEncounters, ActivityEncounterChoices, SettingHelp.HuntEncountersHelp))
            {
                this.Config.HuntEncounters = huntEncounters;
                this.SaveTracking();
            }

            this.HuntGroups.Draw(group_options, this.Config.HuntDefaultGroupIds, GroupSource.HuntDefault, DefaultGroupsHelp, this.SaveTracking);
        }

        using (SettingsSection.Begin(FatesHeading))
        {
            var fateEncounters = this.Config.FateEncounters;
            if (Helper.DrawEnumPillRow(SettingHelp.HuntEncountersLabel, ref fateEncounters, ActivityEncounterChoices, SettingHelp.FateEncountersHelp))
            {
                this.Config.FateEncounters = fateEncounters;
                this.SaveTracking();
            }

            var showFates = this.Config.ShowFatesInEncounters;
            if (Helper.Checkbox(SettingHelp.ShowInEncountersLabel, "Fates", ref showFates, true, SettingHelp.ShowFatesInEncountersHelp))
            {
                this.Config.ShowFatesInEncounters = showFates;
                this.SaveTracking();
            }

            this.FateGroups.Draw(group_options, this.Config.FateDefaultGroupIds, GroupSource.FateDefault, DefaultGroupsHelp, this.SaveTracking);
        }

        using (SettingsSection.Begin(InteractionsHeading))
        {
            var saveEmotes = this.Config.SaveEmotes;
            if (Helper.Checkbox(SettingHelp.SaveEmotesLabel, ref saveEmotes))
            {
                this.Config.SaveEmotes = saveEmotes;
                this.SaveTracking();
            }

            if (this.Config.SaveEmotes)
            {
                var groupInteractions = this.Config.GroupInteractions;
                if (Helper.Checkbox(SettingHelp.GroupInteractionsLabel, ref groupInteractions))
                {
                    this.Config.GroupInteractions = groupInteractions;
                    this.SaveTracking();
                }

                var saveAll = this.Config.SaveAllInteractions;
                if (Helper.Checkbox(SettingHelp.SaveAllInteractionsLabel, ref saveAll))
                {
                    this.Config.SaveAllInteractions = saveAll;
                    this.SaveTracking();
                }
            }
        }

        using (SettingsSection.Begin(PassersbyHeading))
        {
            if (this.DrawTrackPassersby())
            {
                var encounters = this.Config.OverworldEncounters;
                if (Helper.DrawEnumPillRow(SettingHelp.OverworldEncountersLabel, ref encounters, OverworldEncounterChoices, SettingHelp.OverworldEncountersHelp))
                {
                    this.Config.OverworldEncounters = encounters;
                    this.SaveTracking();
                }

                var proximity = this.Config.OverworldProximity;
                if (Helper.DrawPillRow(SettingHelp.OverworldProximityLabel, ref proximity, OverworldProximity.Labels, SettingHelp.OverworldProximityHelp))
                {
                    this.Config.OverworldProximity = proximity;
                    this.SaveTracking();
                }

                var areas = this.Config.OverworldAreas;
                if (Helper.DrawEnumPillRow(SettingHelp.OverworldAreasLabel, ref areas, OverworldAreaChoices, SettingHelp.OverworldAreasHelp))
                {
                    this.Config.OverworldAreas = areas;
                    this.SaveTracking();
                }

                var saveEmpty = this.Config.SaveEmptyZones;
                if (Helper.Checkbox(SettingHelp.SaveEmptyZonesLabel, ref saveEmpty))
                {
                    this.Config.SaveEmptyZones = saveEmpty;
                    this.SaveTracking();
                    if (!saveEmpty)
                    {
                        Task.Run(EncounterService.DeleteEmptyVisits);
                    }
                }

                this.DrawDefaultGroups(tracking_location_config, LocationType.Overworld, group_options);
            }
        }
    }

    private bool DrawTrackPassersby()
    {
        var passersby = this.Config.TrackPassersby;
        if (Helper.Checkbox(SettingHelp.TrackPassersbyLabel, ref passersby))
        {
            this.Config.TrackPassersby = passersby;
            this.SaveTracking();
        }

        return this.Config.TrackPassersby;
    }

    #endregion
}
