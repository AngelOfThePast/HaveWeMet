using System;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Resource;
using HaveWeMet.Windows.Components;
using HaveWeMet.Windows.Helpers;

namespace HaveWeMet.Windows.Config.Components;

public class WindowComponent : ConfigViewComponent
{
    private const string ThemeLabel = "Theme";
    private const string AppearanceLabel = "Appearance";
    private const string ThemeRowId = "##theme";
    private const string AppearanceRowId = "##appearance";
    private const float ThemeControlWidth = 200f;
    private const int DarkIndex = 0;
    private const int LightIndex = 1;

    private const string EncounterListTabLabel = "Encounter List";
    private const float AppearanceSpacing = 6f;
    private const string EncounterListTodoHeading = "To do";
    private const int MinRecentLimit = 1;
    private const int MaxRecentLimit = 500;
    private const int LimitDigits = 3;
    private const float LimitFieldWidth = 72f;

    private const string WindowHeading = "Window";
    private const string StyleHeading = "Style";
    private const string DatesHeading = "Dates and times";
    private const string YearDisplayLabel = "Year";
    private const string DateOrderLabel = "Date format";
    private const string TimeDisplayLabel = "Time format";
    private const int DateChoiceWidth = 200;

    private readonly PillTabs Tabs = new("WindowTabs");
    private string RecentLimitText = string.Empty;
    private bool IsEditingRecentLimit;

    private static readonly string[] AppearanceChoices = ["Dark", "Light"];

    public delegate void WindowConfigComponent_WindowConfigChangedDelegate();

    public event WindowConfigComponent_WindowConfigChangedDelegate? WindowConfigComponent_WindowConfigChanged;

    public override void Draw()
    {
        Tabs.Draw(
        [
            new PillTab(Language.General, DrawGeneralTab),
            new PillTab(Language.PlayerList, DrawPlayerListTab),
            new PillTab(EncounterListTabLabel, DrawEncounterListTab),
        ]);
    }

    private void DrawThemeRow()
    {
        var selected = GlassThemes.IndexOf(Config.GlassFamily);
        Gw.BeginRow(ThemeLabel, default, ThemeRowId);
        ImGui.SetNextItemWidth(ThemeControlWidth * ImGuiHelpers.GlobalScale);
        ImGui.PushID(ThemeRowId);
        var changed = Gw.ComboBox(ref selected, GlassThemes.FamilyLabels);
        ImGui.PopID();
        Gw.EndRow();

        if (!changed)
            return;

        Config.GlassFamily = GlassThemes.Families[selected];
        ServiceContext.ConfigService.SaveConfig(Config);
    }

    private void DrawAppearanceRow()
    {
        var selected = Config.GlassLight ? LightIndex : DarkIndex;
        Gw.BeginRow(AppearanceLabel, default, AppearanceRowId);
        ImGui.SetNextItemWidth(ThemeControlWidth * ImGuiHelpers.GlobalScale);
        var changed = Gw.Segmented(ref selected, AppearanceChoices);
        Gw.EndRow();

        if (!changed)
            return;

        Config.GlassLight = selected == LightIndex;
        ServiceContext.ConfigService.SaveConfig(Config);
    }

    private void DrawGeneralTab()
    {
        ImGuiHelpers.ScaledDummy(1f);
        PanelText.Heading(WindowHeading);
        var isWindowPositionLocked = Config.IsWindowPositionLocked;
        if (Helper.Checkbox(Language.LockWindowPosition, ref isWindowPositionLocked))
        {
            Config.IsWindowPositionLocked = isWindowPositionLocked;
            ServiceContext.ConfigService.SaveConfig(Config);
            WindowConfigComponent_WindowConfigChanged?.Invoke();
        }

        var isWindowSizeLocked = Config.IsWindowSizeLocked;
        if (Helper.Checkbox(Language.LockWindowSize, ref isWindowSizeLocked))
        {
            Config.IsWindowSizeLocked = isWindowSizeLocked;
            ServiceContext.ConfigService.SaveConfig(Config);
            WindowConfigComponent_WindowConfigChanged?.Invoke();
        }

        ImGuiHelpers.ScaledDummy(AppearanceSpacing);
        PanelText.Heading(StyleHeading);
        DrawThemeRow();
        DrawAppearanceRow();

        ImGuiHelpers.ScaledDummy(AppearanceSpacing);
        PanelText.Heading(DatesHeading);
        DrawDateRows();
    }

    private void DrawDateRows()
    {
        var yearDisplay = (int)Config.DateYearDisplay;
        if (DrawChoiceRow(YearDisplayLabel, "###DateYearDisplay", ref yearDisplay, EncounterFormat.YearDisplayLabels))
            SaveDateSetting(() => Config.DateYearDisplay = (DateYearDisplay)yearDisplay);

        var dateOrder = (int)Config.DateOrder;
        if (DrawChoiceRow(DateOrderLabel, "###DateOrder", ref dateOrder, EncounterFormat.DateOrderLabels))
            SaveDateSetting(() => Config.DateOrder = (DateOrder)dateOrder);

        var timeDisplay = (int)Config.TimeDisplay;
        if (DrawChoiceRow(TimeDisplayLabel, "###TimeDisplay", ref timeDisplay, EncounterFormat.TimeDisplayLabels))
            SaveDateSetting(() => Config.TimeDisplay = (TimeDisplay)timeDisplay);
    }

    private static bool DrawChoiceRow(string label, string id, ref int selected, string[] choices)
    {
        using var row = Helper.BeginSettingRow(label, $"{id}_Row");
        return Helper.Combo(id, ref selected, choices, DateChoiceWidth, false, false);
    }

    private void SaveDateSetting(Action apply)
    {
        apply();
        ServiceContext.ConfigService.SaveConfig(Config);
    }


    private void DrawPlayerListTab()
    {
        ImGuiHelpers.ScaledDummy(1f);
        var showPlayerFilter = Config.ShowPlayerFilter;
        if (Helper.Checkbox(Language.ShowPlayerFilter, ref showPlayerFilter))
        {
            Config.ShowPlayerFilter = showPlayerFilter;
            ServiceContext.ConfigService.SaveConfig(Config);
        }

        var showPlayerCountInFilter = Config.ShowPlayerCountInFilter;
        if (Helper.Checkbox(Language.ShowPlayerCountInFilter, ref showPlayerCountInFilter))
        {
            Config.ShowPlayerCountInFilter = showPlayerCountInFilter;
            ServiceContext.ConfigService.SaveConfig(Config);
        }

        var showSearchBox = Config.ShowSearchBox;
        if (Helper.Checkbox(Language.ShowSearchBox, ref showSearchBox))
        {
            Config.ShowSearchBox = showSearchBox;
            ServiceContext.ConfigService.SaveConfig(Config);
        }

        var searchType = Config.SearchType;
        if (Helper.Combo(Language.SearchType, ref searchType))
        {
            Config.SearchType = searchType;
            ServiceContext.ConfigService.SaveConfig(Config);
        }

        ImGuiHelpers.ScaledDummy(1f);

        var showCategorySeparator = Config.ShowCategorySeparator;
        if (Helper.Checkbox(Language.ShowCategorySeparator, ref showCategorySeparator))
        {
            Config.ShowCategorySeparator = showCategorySeparator;
            ServiceContext.ConfigService.SaveConfig(Config);
        }

        var preserveMainWindowState = Config.PreserveMainWindowState;
        if (Helper.Checkbox(Language.PreserveMainWindowState, ref preserveMainWindowState))
        {
            Config.PreserveMainWindowState = preserveMainWindowState;
            ServiceContext.ConfigService.SaveConfig(Config);
        }

        DrawNoGroupPlacement();
        DrawRecentPlayersLimit();
    }

    private void DrawNoGroupPlacement()
    {
        var noCategoryPlacement = Config.NoCategoryPlacement;
        if (!Helper.Combo(Language.NoCategoryPlacement, ref noCategoryPlacement, 80))
            return;

        Config.NoCategoryPlacement = noCategoryPlacement;
        ServiceContext.ConfigService.SaveConfig(Config);
        NotifyConfigChanged();
    }

    private static readonly string[] EncounterListTodos =
    [
        "Choose which duty types appear in the list",
        "Hide encounters with no other players",
        "Show cleared or not cleared on each row",
        "Show the duty name on each row",
        "Sort order: newest or oldest first",
        "Group encounters by duty",
        "Show the number of players in each encounter",
        "Remember the last selected filter",
        "Show the encounter count in the filter",
    ];

    private static void DrawEncounterListTab()
    {
        ImGuiHelpers.ScaledDummy(1f);
        ImGui.TextDisabled(EncounterListTodoHeading);
        foreach (var todo in EncounterListTodos)
            ImGui.BulletText(todo);
    }

    private void DrawRecentPlayersLimit()
    {
        using var row = Helper.BeginSettingRow(Language.RecentPlayersThreshold, "###RecentPlayersLimitRow");
        if (!IsEditingRecentLimit)
            RecentLimitText = Config.RecentPlayersLimit.ToString();

        ImGui.SetNextItemWidth(LimitFieldWidth * ImGuiHelpers.GlobalScale);
        if (Helper.GlassSearch("###RecentLimitField", string.Empty, ref RecentLimitText, LimitDigits) && int.TryParse(RecentLimitText, out var typed))
            SetRecentLimit(typed);

        IsEditingRecentLimit = ImGui.IsItemActive();
    }

    private void SetRecentLimit(int value)
    {
        var limit = Math.Clamp(value, MinRecentLimit, MaxRecentLimit);
        if (limit == Config.RecentPlayersLimit)
            return;

        Config.RecentPlayersLimit = limit;
        ServiceContext.ConfigService.SaveConfig(Config);
        ServiceContext.PlayerCacheService.TrimRecentPlayers();
    }
}
