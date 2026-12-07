using System;
using System.Linq;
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
    private const float ThemeControlWidth = 200f;
    private const float PillCellPadding = 12f;
    private const int DarkIndex = 0;
    private const int LightIndex = 1;

    private const string EncounterListTabLabel = "Encounter List";
    private const string ClearedHeading = "Cleared encounters";
    private const string FilterHeading = "Filter";
    private const string SearchHeading = "Search";
    private const string ListHeading = "List";
    private const string RowsHeading = "Rows";
    private const string EncounterPageHeading = "Encounter page";
    private const string ClearedColorKey = "ClearedColor";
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
    private readonly TagIconPicker ClearedIconPicker = new("##ClearedIconPicker");
    private string RecentLimitText = string.Empty;
    private bool IsEditingRecentLimit;

    private static readonly string[] AppearanceChoices = ["Dark", "Light"];
    private static readonly string[] EncounterSortLabels = ["Newest first", "Oldest first", "Alphabetical"];
    private static readonly string[] EncounterTimeLabels = ["Hidden", "Date and time", "Time ago"];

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
        var changed = GlassControls.ComboBox(ref selected, GlassThemes.FamilyLabels);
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
        if (DrawPillRow(AppearanceLabel, ref selected, AppearanceChoices))
            SaveSetting(() => Config.GlassLight = selected == LightIndex);
    }

    private static bool DrawPillRow(string label, ref int selected, string[] choices)
    {
        using var row = Helper.BeginSettingRow(label, $"###{label}_PillRow");
        using var id = ImRaii.PushId(label);
        ImGui.SetNextItemWidth(PillWidth(choices));
        return GlassControls.Segmented(ref selected, choices);
    }

    private static bool DrawEnumPillRow<T>(string label, ref T value) where T : struct, Enum
    {
        var selected = Convert.ToInt32(value);
        if (!DrawPillRow(label, ref selected, Enum.GetNames<T>().Select(Utils.GetLoc).ToArray()))
            return false;

        value = (T)Enum.ToObject(typeof(T), selected);
        return true;
    }

    private static float PillWidth(string[] choices)
    {
        var cellWidth = choices.Max(choice => ImGui.CalcTextSize(choice).X) + (PillCellPadding * 2 * ImGuiHelpers.GlobalScale);
        return Math.Max(ThemeControlWidth * ImGuiHelpers.GlobalScale, cellWidth * choices.Length);
    }

    private void DrawGeneralTab()
    {
        using (SettingsSection.Begin(WindowHeading))
            DrawWindowLockRows();

        using (SettingsSection.Begin(StyleHeading))
        {
            DrawThemeRow();
            DrawAppearanceRow();
        }

        using (SettingsSection.Begin(DatesHeading))
            DrawDateRows();
    }

    private void DrawWindowLockRows()
    {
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

        DrawSettingToggle(SettingHelp.PreserveWindowStateLabel, Config.PreserveMainWindowState, value => Config.PreserveMainWindowState = value);
    }

    private void DrawSettingToggle(string label, bool value, Action<bool> apply)
    {
        if (!Helper.Checkbox(label, ref value))
            return;

        apply(value);
        ServiceContext.ConfigService.SaveConfig(Config);
    }

    private void DrawDateRows()
    {
        var yearDisplay = (int)Config.DateYearDisplay;
        if (DrawChoiceRow(YearDisplayLabel, "###DateYearDisplay", ref yearDisplay, EncounterFormat.YearDisplayLabels))
            SaveSetting(() => Config.DateYearDisplay = (DateYearDisplay)yearDisplay);

        var dateOrder = (int)Config.DateOrder;
        if (DrawChoiceRow(DateOrderLabel, "###DateOrder", ref dateOrder, EncounterFormat.DateOrderLabels))
            SaveSetting(() => Config.DateOrder = (DateOrder)dateOrder);

        var timeDisplay = (int)Config.TimeDisplay;
        if (DrawChoiceRow(TimeDisplayLabel, "###TimeDisplay", ref timeDisplay, EncounterFormat.TimeDisplayLabels))
            SaveSetting(() => Config.TimeDisplay = (TimeDisplay)timeDisplay);
    }

    private static bool DrawChoiceRow(string label, string id, ref int selected, string[] choices)
    {
        using var row = Helper.BeginSettingRow(label, $"{id}_Row");
        return Helper.Combo(id, ref selected, choices, DateChoiceWidth, false, false);
    }

    private void SaveSetting(Action apply)
    {
        apply();
        ServiceContext.ConfigService.SaveConfig(Config);
    }


    private void DrawPlayerListTab()
    {
        using (SettingsSection.Begin(FilterHeading))
        {
            DrawSettingToggle(Language.ShowPlayerFilter, Config.ShowPlayerFilter, value => Config.ShowPlayerFilter = value);
            DrawSettingToggle(Language.ShowPlayerCountInFilter, Config.ShowPlayerCountInFilter, value => Config.ShowPlayerCountInFilter = value);
        }

        using (SettingsSection.Begin(SearchHeading))
        {
            DrawSettingToggle(Language.ShowSearchBox, Config.ShowSearchBox, value => Config.ShowSearchBox = value);
            DrawPlayerSearchType();
        }

        using (SettingsSection.Begin(ListHeading))
        {
            DrawSettingToggle(Language.ShowCategorySeparator, Config.ShowCategorySeparator, value => Config.ShowCategorySeparator = value);
            DrawNoGroupPlacement();
            DrawRecentPlayersLimit();
        }
    }

    private void DrawPlayerSearchType()
    {
        var searchType = Config.SearchType;
        if (DrawEnumPillRow(Language.SearchType, ref searchType))
            SaveSetting(() => Config.SearchType = searchType);
    }

    private void DrawNoGroupPlacement()
    {
        var noCategoryPlacement = Config.NoCategoryPlacement;
        if (!DrawEnumPillRow(Language.NoCategoryPlacement, ref noCategoryPlacement))
            return;

        Config.NoCategoryPlacement = noCategoryPlacement;
        ServiceContext.ConfigService.SaveConfig(Config);
        NotifyConfigChanged();
    }

    private void DrawEncounterListTab()
    {
        using (SettingsSection.Begin(FilterHeading))
        {
            DrawSettingToggle(SettingHelp.ShowEncounterFilterLabel, Config.ShowEncounterFilter, value => Config.ShowEncounterFilter = value);
            DrawSettingToggle(SettingHelp.ShowEncounterCountLabel, Config.ShowEncounterCountInFilter, value => Config.ShowEncounterCountInFilter = value);
            DrawExcludedDutyTypes();
        }

        using (SettingsSection.Begin(SearchHeading))
        {
            DrawSettingToggle(SettingHelp.ShowEncounterSearchLabel, Config.ShowEncounterSearchBox, value => Config.ShowEncounterSearchBox = value);
            DrawEncounterSearchType();
        }

        using (SettingsSection.Begin(RowsHeading))
        {
            DrawEncounterTimeDisplay();
            DrawEncounterSortOrder();
        }

        using (SettingsSection.Begin(ClearedHeading))
        {
            DrawClearedColorRow();
            DrawClearedIconRow();
        }

        using (SettingsSection.Begin(EncounterPageHeading))
            DrawSettingToggle(SettingHelp.ShowYourCharacterLabel, Config.ShowYourCharacterOnEncounters, value => Config.ShowYourCharacterOnEncounters = value);
    }

    private void DrawExcludedDutyTypes()
    {
        var options = DutyCategories.All.Select(category => new Helper.CheckOption((int)category, DutyCategories.Name(category), DutyCategories.Icon(category))).ToList();
        var excludedIds = Config.ExcludedDutyCategories.Select(category => (int)category).ToList();
        if (Helper.CheckCombo(SettingHelp.ExcludedDutyTypesLabel, options, excludedIds))
            SaveSetting(() => Config.ExcludedDutyCategories = excludedIds.Select(id => (DutyCategory)id).ToList());
    }

    private void DrawEncounterSortOrder()
    {
        var sortOrder = (int)Config.EncounterSortOrder;
        if (DrawPillRow(SettingHelp.EncounterSortLabel, ref sortOrder, EncounterSortLabels))
            SaveSetting(() => Config.EncounterSortOrder = (EncounterSortOrder)sortOrder);
    }

    private void DrawEncounterTimeDisplay()
    {
        var timeDisplay = (int)Config.EncounterTimeDisplay;
        if (DrawPillRow(SettingHelp.EncounterTimeLabel, ref timeDisplay, EncounterTimeLabels))
            SaveSetting(() => Config.EncounterTimeDisplay = (EncounterTimeDisplay)timeDisplay);
    }

    private void DrawClearedColorRow()
    {
        using var row = Helper.BeginSettingRow(SettingHelp.ClearedColorLabel, "###ClearedColorRow");
        var color = ClearedMark.Color;
        if (Helper.SimpleUiColorPicker(ClearedColorKey, Config.ClearedColorId, ref color, false))
            SaveSetting(() => Config.ClearedColorId = Sheets.FindClosestUiColor(color).Id);
    }

    private void DrawClearedIconRow()
    {
        using var row = Helper.BeginSettingRow(SettingHelp.ClearedIconLabel, "###ClearedIconRow");
        if (TagIconPicker.DrawButton("##ClearedIconButton", Config.ClearedIcon, ImGui.GetColorU32(ClearedMark.Color)))
            ClearedIconPicker.Open();

        if (ClearedIconPicker.Draw() is { } choice)
            SaveSetting(() => Config.ClearedIcon = choice);
    }

    private void DrawEncounterSearchType()
    {
        var searchType = Config.EncounterSearchType;
        if (DrawEnumPillRow(SettingHelp.EncounterSearchTypeLabel, ref searchType))
            SaveSetting(() => Config.EncounterSearchType = searchType);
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
