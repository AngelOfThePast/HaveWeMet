using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Glasswork;

namespace HaveWeMet;

public class PvpSettingsSections
{
    #region Fields

    private const string Explanation = "PvP matches use the default PvP settings. A mode can have its own settings on top of that, and its own setting wins. A setting that ends up matching the default goes back to it.";
    private const string DefaultHeading = "Default PvP Settings";
    private const string ModeHeading = "Mode Settings";
    private const string ModeLabel = "PvP Mode";
    private const string ChooseMode = "Choose a mode";
    private const string ModeHelp = "Pick a mode to give it its own settings.";
    private const string DefaultGroupsHelp = "The groups new players met in PvP are placed in.";
    private const string RestoreLabel = "Restore Default Settings";
    private const int PickerWidth = 250;
    private static readonly string[] TrackingChoices = ["Never", "Party", "Team", "Match"];
    private readonly DefaultGroupsRow DefaultGroups = new("PvpDefault");
    private readonly DefaultGroupsRow ModeGroups = new("PvpMode");
    private int SelectedModeIndex;

    #endregion

    #region Properties

    private static PvpTrackingConfig Config => ServiceContext.ConfigService.GetConfig().Pvp;

    #endregion

    #region Methods

    public void Draw(IReadOnlyList<Helper.CheckOption> group_options)
    {
        ImGuiHelpers.ScaledDummy(1f);
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
        {
            Helper.TextWrapped(Explanation);
        }

        using (SettingsSection.Begin(DefaultHeading))
        {
            this.DrawDefaults(group_options);
        }

        if (this.DrawModePicker() is not { } mode)
        {
            return;
        }

        using (SettingsSection.Begin(ModeHeading))
        {
            this.DrawMode(mode, group_options);
        }
    }

    private void DrawDefaults(IReadOnlyList<Helper.CheckOption> group_options)
    {
        var config = Config;
        var tracking = config.Tracking;
        if (Helper.DrawEnumPillRow(Language.AddPlayers, ref tracking, TrackingChoices, SettingHelp.PvpTrackingHelp))
        {
            Change(() => config.Tracking = tracking);
        }

        var showKda = config.ShowKda;
        if (Helper.Checkbox(SettingHelp.ShowKda, ref showKda))
        {
            Change(() => config.ShowKda = showKda);
        }

        var showMatchResult = config.ShowMatchResult;
        if (Helper.Checkbox(SettingHelp.ShowMatchResult, ref showMatchResult))
        {
            Change(() => config.ShowMatchResult = showMatchResult);
        }

        var showMatchStatistics = config.ShowMatchStatistics;
        if (Helper.Checkbox(SettingHelp.ShowMatchStatistics, ref showMatchStatistics))
        {
            Change(() => config.ShowMatchStatistics = showMatchStatistics);
        }

        var showMedals = config.ShowMedals;
        if (Helper.Checkbox(SettingHelp.ShowMedals, ref showMedals))
        {
            Change(() => config.ShowMedals = showMedals);
        }

        var splitModesByMap = config.SplitModesByMap;
        if (Helper.Checkbox(SettingHelp.SplitModesByMap, ref splitModesByMap))
        {
            Change(() => config.SplitModesByMap = splitModesByMap);
        }

        this.DefaultGroups.Draw(group_options, config.DefaultGroupIds, GroupSource.PvpDefault, DefaultGroupsHelp, Save);
    }

    private PvpMode? DrawModePicker()
    {
        var names = PvpModes.All.Select(PvpModes.Name)
                                .Prepend(ChooseMode);
        Helper.Combo(ModeLabel, nameof(ModeLabel), ref this.SelectedModeIndex, names, PickerWidth, ModeHelp);
        return this.SelectedModeIndex > 0 ? PvpModes.All[this.SelectedModeIndex - 1] : null;
    }

    private void DrawMode(PvpMode mode, IReadOnlyList<Helper.CheckOption> group_options)
    {
        var layer = PvpSettings.ModeLayer(mode);
        var inherited = PvpSettings.Defaults();
        var key = $"PvpMode{mode}";
        DrawTrackingRow(key, layer?.Tracking, inherited.Tracking, value => PvpSettings.EditModeLayer(mode).Tracking = value);
        DrawToggleRow(key, SettingHelp.ShowKda, layer?.ShowKda, inherited.ShowKda, value => PvpSettings.EditModeLayer(mode).ShowKda = value);
        DrawToggleRow(key, SettingHelp.ShowMatchResult, layer?.ShowMatchResult, inherited.ShowMatchResult, value => PvpSettings.EditModeLayer(mode).ShowMatchResult = value);
        DrawToggleRow(key, SettingHelp.ShowMatchStatistics, layer?.ShowMatchStatistics, inherited.ShowMatchStatistics, value => PvpSettings.EditModeLayer(mode).ShowMatchStatistics = value);
        DrawToggleRow(key, SettingHelp.ShowMedals, layer?.ShowMedals, inherited.ShowMedals, value => PvpSettings.EditModeLayer(mode).ShowMedals = value);
        this.DrawModeGroups(mode, key, layer?.DefaultGroupIds, inherited.DefaultGroupIds, group_options);
        if (GlassControls.Button($"{RestoreLabel}###{key}_Restore"))
        {
            Change(() => Config.ModeSettings.Remove(mode));
        }
    }

    private static void DrawTrackingRow(string key, PvpTracking? own, PvpTracking inherited, Action<PvpTracking?> set)
    {
        var selected = (int)(own ?? inherited);
        var rowKey = $"{key}_Tracking";
        using var row = Helper.BeginSettingRow(Language.AddPlayers, $"###{rowKey}_Row", SettingHelp.PvpTrackingHelp);
        using var choice = BeginChoice(rowKey, own == null, () => set(null));
        ImGui.SetNextItemWidth(Helper.PillWidth(TrackingChoices));
        if (GlassControls.Segmented(ref selected, TrackingChoices))
        {
            Change(() => set((PvpTracking)selected));
        }
    }

    private static void DrawToggleRow(string key, string label, bool? own, bool inherited, Action<bool?> set)
    {
        var value = own ?? inherited;
        var rowKey = $"{key}_{label}";
        using var row = Helper.BeginSettingRow(label, $"###{rowKey}_Row");
        using var choice = BeginChoice(rowKey, own == null, () => set(null));
        if (Helper.Toggle($"##{rowKey}_Toggle", ref value))
        {
            Change(() => set(value));
        }
    }

    private void DrawModeGroups(PvpMode mode, string key, List<int>? own, IReadOnlyList<int> inherited, IReadOnlyList<Helper.CheckOption> group_options)
    {
        var groupIds = (own ?? inherited).ToList();
        this.ModeGroups.Draw(
            group_options,
            groupIds,
            GroupSource.PvpModeDefault(mode),
            DefaultGroupsHelp,
            () => Change(() => PvpSettings.EditModeLayer(mode).DefaultGroupIds = groupIds),
            () => BeginChoice($"{key}_Groups", own == null, () => PvpSettings.EditModeLayer(mode).DefaultGroupIds = null));
    }

    private static InheritChoice BeginChoice(string key, bool is_inheriting, Action reset)
    {
        var choice = InheritChoice.Begin(key, is_inheriting, InheritChoice.SourceLabel(null), out var resetClicked);
        if (resetClicked)
        {
            Change(reset);
        }

        return choice;
    }

    private static void Change(Action change)
    {
        change();
        Save();
    }

    private static void Save()
    {
        PvpSettings.Prune();
        ServiceContext.ConfigService.SaveConfig(ServiceContext.ConfigService.GetConfig());
    }

    #endregion
}
