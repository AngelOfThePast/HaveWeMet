using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Bindings.ImGui;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;

namespace HaveWeMet;

public class PvpSettingsSections
{
    #region Fields

    private const int PickerWidth = 250;
    private int SelectedModeIndex;

    #endregion

    #region Properties

    private static string[] TrackingChoices => [Language.Never, Language.Party, Language.Team, Language.Match];

    private DefaultGroupsRow DefaultGroups { get; } = new("PvpDefault");
    private DefaultGroupsRow ModeGroups { get; } = new("PvpMode");

    private static PvpTrackingConfig Config => ServiceContext.ConfigService.GetConfig().Pvp;

    #endregion

    #region Drawing

    public void Draw(IReadOnlyList<DropdownOption> group_options)
    {
        ImGuiHelpers.ScaledDummy(1f);
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
        {
            PanelText.Wrapped(Language.PvpSettingsExplanation);
        }

        this.DrawDefaultSettings(group_options);
        var names = PvpModes.All.Select(PvpModes.Name)
                                .Prepend(Language.ChoosePvpMode);
        Dropdown.DrawRow(Language.PvpMode, ref this.SelectedModeIndex, names, PickerWidth, Language.PvpModeHelp);
        if (this.SelectedModeIndex > 0)
        {
            this.DrawModeSettings(PvpModes.All[this.SelectedModeIndex - 1], group_options);
        }
    }

    private void DrawDefaultSettings(IReadOnlyList<DropdownOption> group_options)
    {
        using (SettingsSection.Begin(Language.DefaultPvpSettings))
        {
            var config = Config;
            var tracking = config.Tracking;
            if (SettingControls.EnumPillRow(Language.AddPlayers, ref tracking, TrackingChoices, Language.PvpTrackingHelp))
            {
                config.Tracking = tracking;
                Save();
            }

            var showKda = config.ShowKda;
            if (SettingControls.ToggleRow(Language.ShowKda, ref showKda))
            {
                config.ShowKda = showKda;
                Save();
            }

            var showMatchResult = config.ShowMatchResult;
            if (SettingControls.ToggleRow(Language.ShowMatchResult, ref showMatchResult))
            {
                config.ShowMatchResult = showMatchResult;
                Save();
            }

            var showMatchStatistics = config.ShowMatchStatistics;
            if (SettingControls.ToggleRow(Language.ShowMatchStatistics, ref showMatchStatistics))
            {
                config.ShowMatchStatistics = showMatchStatistics;
                Save();
            }

            var showMedals = config.ShowMedals;
            if (SettingControls.ToggleRow(Language.ShowMedals, ref showMedals))
            {
                config.ShowMedals = showMedals;
                Save();
            }

            var splitModesByMap = config.SplitModesByMap;
            if (SettingControls.ToggleRow(Language.SplitModesByMap, ref splitModesByMap))
            {
                config.SplitModesByMap = splitModesByMap;
                Save();
            }

            this.DefaultGroups.Draw(group_options, config.DefaultGroupIds, GroupSource.PvpDefault, Language.PvpDefaultGroupsHelp, Save);
        }
    }

    private void DrawModeSettings(PvpMode mode, IReadOnlyList<DropdownOption> group_options)
    {
        using (SettingsSection.Begin(Language.PvpModeSettings))
        {
            var layer = PvpSettings.ModeLayer(mode);
            var inherited = PvpSettings.Defaults();
            var key = $"PvpMode{mode}";
            DrawTrackingRow(key, layer?.Tracking, inherited.Tracking, v => PvpSettings.EditModeLayer(mode).Tracking = v);
            DrawToggleRow(key, Language.ShowKda, layer?.ShowKda, inherited.ShowKda, v => PvpSettings.EditModeLayer(mode).ShowKda = v);
            DrawToggleRow(key, Language.ShowMatchResult, layer?.ShowMatchResult, inherited.ShowMatchResult, v => PvpSettings.EditModeLayer(mode).ShowMatchResult = v);
            DrawToggleRow(key, Language.ShowMatchStatistics, layer?.ShowMatchStatistics, inherited.ShowMatchStatistics, v => PvpSettings.EditModeLayer(mode).ShowMatchStatistics = v);
            DrawToggleRow(key, Language.ShowMedals, layer?.ShowMedals, inherited.ShowMedals, v => PvpSettings.EditModeLayer(mode).ShowMedals = v);

            var own = layer?.DefaultGroupIds;
            var groupIds = (own ?? inherited.DefaultGroupIds).ToList();
            this.ModeGroups.Draw(group_options, groupIds, GroupSource.PvpModeDefault(mode), Language.PvpDefaultGroupsHelp,
                () => Change(() => PvpSettings.EditModeLayer(mode).DefaultGroupIds = groupIds),
                () => BeginChoice($"{key}_Groups", own == null, () => PvpSettings.EditModeLayer(mode).DefaultGroupIds = null));

            if (GlassControls.Button($"{Language.RestoreDefaultSettings}###{key}_Restore"))
            {
                Config.ModeSettings.Remove(mode);
                Save();
            }
        }
    }

    private static void DrawTrackingRow(string key, PvpTracking? own, PvpTracking inherited, Action<PvpTracking?> set)
    {
        var selected = (int)(own ?? inherited);
        var rowKey = $"{key}_Tracking";
        using var rowScope = SettingRow.Begin(Language.AddPlayers, $"###{rowKey}_Row", Language.PvpTrackingHelp);
        using var choice = BeginChoice(rowKey, own == null, () => set(null));
        ImGui.SetNextItemWidth(SettingControls.PillsWidth(TrackingChoices));
        if (GlassControls.Segmented(ref selected, TrackingChoices))
        {
            Change(() => set((PvpTracking)selected));
        }
    }

    private static void DrawToggleRow(string key, string label, bool? own, bool inherited, Action<bool?> set)
    {
        var shownValue = own ?? inherited;
        var rowKey = $"{key}_{label}";
        using var rowScope = SettingRow.Begin(label, $"###{rowKey}_Row");
        using var choice = BeginChoice(rowKey, own == null, () => set(null));
        if (GlassControls.Toggle(ref shownValue, $"##{rowKey}_Toggle"))
        {
            Change(() => set(shownValue));
        }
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

    #endregion

    #region Actions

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
