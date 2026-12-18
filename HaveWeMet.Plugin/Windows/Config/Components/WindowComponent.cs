using System;
using System.Collections.Generic;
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
    #region Fields

    private const string PlayerSortLabel = "Sort Players";
    private const string PlayerSortHelp = "How the player list is ordered. Marked Players goes group by group when it shows all groups. The Recently Seen and Most Seen lists keep their own order.";
    private static readonly string[] PlayerSortChoices = ["A to Z", "Recently seen", "Most seen"];
    private const string OverrideSeenIconsLabel = "Match Icons to Seen Lists";
    private const string OverrideSeenIconsHelp = "In Recently Seen, job and duty type icons show what each player did last. In Most Seen, they show what each player does most. Other lists keep your icon settings.";
    private const string TimesSeenHeading = "Filter by Times Seen in Content";
    private const string FilterByTimesSeenLabel = "Adjust how often you need to have seen a player for them to show up on your player list";
    private const string FilterByTimesSeenHelp = "Hides players you have not seen often enough. Players by Content Type and Marked Players still show everyone, and so does the filter button beside the search box.";
    private const string TimesSeenNeededLabel = "Default Times Seen Needed to Show Up";
    private const string TimesSeenNeededHelp = "How many times you need to have seen someone before they show up in the player list. 1 shows everyone.";
    private const string FilterByContentLabel = "Set Individual Thresholds by Content Type";
    private const string FilterByContentHelp = "Gives each content type its own number. 0 uses the default above. 1 shows everyone you have seen there. Anything higher is how many times you need to have seen someone in that content.";
    private const string ThresholdsNote = "If a player doesn't meet any of these thresholds, they will not show up on the player list.";
    private const string HuntsName = "Hunts";
    private const string PassersbyName = "Passersby";
    private static readonly DutyCategory[] OverworldHideCategories = [DutyCategory.HuntTrain, DutyCategory.Fate, DutyCategory.Interaction, DutyCategory.ZoneVisit];
    private static readonly DutyCategory[] NotHideableCategories = [DutyCategory.Other];
    private readonly SeenMinimumRow SeenMinimum = new();
    private const string PageSizeLabel = "Players per Page";
    private const string PageSizeHelp = "Splits the player list into pages of this many players, with page buttons under the list. All shows one long list.";
    private const string EncounterPageSizeLabel = "Encounters per Page";
    private const string EncounterPageSizeHelp = "Splits the encounter and Overworld lists into pages of this many rows, with page buttons under the list. All shows one long list.";
    private static readonly int[] PageSizes = [100, 200, 300, 500, 1000, 0];
    private static readonly string[] PageSizeChoices = ["100", "200", "300", "500", "1000", "All"];
    private static readonly int[] EncounterPageSizes = [50, 100, 150, 250, 0];
    private static readonly string[] EncounterPageSizeChoices = ["50", "100", "150", "250", "All"];
    private const string ThemeRowId = "##theme";
    private const float ThemeControlWidth = 200f;
    private const int DarkIndex = 0;
    private const int LightIndex = 1;
    private const string EncounterListTabLabel = "Encounter/Overworld List";
    private const string FilterHeading = "Filter";
    private const string SearchHeading = "Search";
    private const string ListHeading = "List";
    private const string RowsHeading = "Rows";
    private const string EncounterPageHeading = "Encounter page";
    private const string WindowHeading = "Window";
    private const string StyleHeading = "Style";
    private const string DatesHeading = "Dates and times";
    private const string HoverHeading = "Hover text";
    private const int DateChoiceWidth = 200;
    private readonly PillTabs Tabs = new("WindowTabs");
    private static readonly string[] AppearanceChoices = ["Dark", "Light"];
    private static readonly string[] EncounterSortLabels = ["Newest first", "Oldest first", "Alphabetical", "Favorites first", "Hated first"];
    private static readonly string[] EncounterTimeLabels = ["Hidden", "Date and time", "Time ago"];
    public event WindowConfigComponent_WindowConfigChangedDelegate? WindowConfigComponent_WindowConfigChanged;

    #endregion

    #region Properties

    private static IEnumerable<SeenMinimumRow.ContentRow> ContentRows => FilterableCategories()
        .Select(category => new SeenMinimumRow.ContentRow(category, HideCategoryName(category), DutyCategories.Icon(category)));

    #endregion

    #region Methods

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
        var rowMin = ImGui.GetCursorScreenPos();
        var rowWidth = ImGui.GetContentRegionAvail().X;
        Gw.BeginRow(SettingHelp.ThemeLabel, default, ThemeRowId);
        ImGui.SetNextItemWidth(ThemeControlWidth * ImGuiHelpers.GlobalScale);
        ImGui.PushID(ThemeRowId);
        var changed = GlassControls.ComboBox(ref selected, GlassThemes.FamilyLabels);
        ImGui.PopID();
        Gw.EndRow();
        Helper.ShowRowHelp(SettingHelp.ThemeLabel, rowMin, rowWidth);

        if (!changed)
        {
            return;
        }

        Config.GlassFamily = GlassThemes.Families[selected];
        ServiceContext.ConfigService.SaveConfig(Config);
    }

    private void DrawAppearanceRow()
    {
        var selected = Config.GlassLight ? LightIndex : DarkIndex;
        if (Helper.DrawPillRow(SettingHelp.AppearanceLabel, ref selected, AppearanceChoices))
        {
            SaveSetting(() => Config.GlassLight = selected == LightIndex);
        }
    }

    private static bool DrawEnumPillRow<T>(string label, ref T value) where T : struct, Enum =>
        Helper.DrawEnumPillRow(label, ref value, Enum.GetNames<T>().Select(Utils.GetLoc).ToArray());

    private void DrawGeneralTab()
    {
        using (SettingsSection.Begin(WindowHeading))
        {
            DrawWindowLockRows();
        }

        using (SettingsSection.Begin(HoverHeading))
        {
            DrawSettingToggle(SettingHelp.ShowTimesMetLabel, Config.ShowTimesMetOnHover, value => Config.ShowTimesMetOnHover = value);
        }

        using (SettingsSection.Begin(StyleHeading))
        {
            DrawThemeRow();
            DrawAppearanceRow();
        }

        using (SettingsSection.Begin(DatesHeading))
        {
            DrawDateRows();
        }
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
        {
            return;
        }

        apply(value);
        ServiceContext.ConfigService.SaveConfig(Config);
    }

    private void DrawDateRows()
    {
        var yearDisplay = (int)Config.DateYearDisplay;
        if (DrawChoiceRow(SettingHelp.YearDisplayLabel, "###DateYearDisplay", ref yearDisplay, EncounterFormat.YearDisplayLabels))
        {
            SaveSetting(() => Config.DateYearDisplay = (DateYearDisplay)yearDisplay);
        }

        var dateOrder = (int)Config.DateOrder;
        if (DrawChoiceRow(SettingHelp.DateOrderLabel, "###DateOrder", ref dateOrder, EncounterFormat.DateOrderLabels))
        {
            SaveSetting(() => Config.DateOrder = (DateOrder)dateOrder);
        }

        var timeDisplay = (int)Config.TimeDisplay;
        if (DrawChoiceRow(SettingHelp.TimeDisplayLabel, "###TimeDisplay", ref timeDisplay, EncounterFormat.TimeDisplayLabels))
        {
            SaveSetting(() => Config.TimeDisplay = (TimeDisplay)timeDisplay);
        }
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
        using (SettingsSection.Begin(ListHeading))
        {
            DrawSettingToggle(SettingHelp.GroupSeparatorLabel, Config.ShowCategorySeparator, value => Config.ShowCategorySeparator = value);
            DrawPlayerSortOrder();
            DrawOverrideSeenIcons();
            DrawPageSize();
        }

        using (SettingsSection.Begin(SearchHeading))
        {
            DrawSettingToggle(Language.ShowSearchBox, Config.ShowSearchBox, value => Config.ShowSearchBox = value);
            DrawPlayerSearchType();
        }

        using (SettingsSection.Begin(FilterHeading))
        {
            DrawSettingToggle(Language.ShowPlayerFilter, Config.ShowPlayerFilter, value => Config.ShowPlayerFilter = value);
            DrawSettingToggle(Language.ShowPlayerCountInFilter, Config.ShowPlayerCountInFilter, value => Config.ShowPlayerCountInFilter = value);
        }

        using (SettingsSection.Begin(TimesSeenHeading))
        {
            DrawTimesSeenFilter();
        }
    }

    private void DrawPlayerSearchType()
    {
        var searchType = Config.SearchType;
        if (DrawEnumPillRow(Language.SearchType, ref searchType))
        {
            SaveSetting(() => Config.SearchType = searchType);
        }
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
            DrawEncounterPageSize();
        }

        using (SettingsSection.Begin(EncounterPageHeading))
        {
            DrawSettingToggle(SettingHelp.ShowYourCharacterLabel, Config.ShowYourCharacterOnEncounters, value => Config.ShowYourCharacterOnEncounters = value);
        }
    }

    private void DrawExcludedDutyTypes()
    {
        var options = DutyCategories.All.Where(category => category != DutyCategory.Interaction).Select(category => new Helper.CheckOption((int)category, DutyCategories.Name(category), DutyCategories.Icon(category))).ToList();
        var excludedIds = Config.ExcludedDutyCategories.Select(category => (int)category).ToList();
        if (Helper.CheckCombo(SettingHelp.ExcludedDutyTypesLabel, options, excludedIds))
        {
            SaveSetting(() => Config.ExcludedDutyCategories = excludedIds.Select(id => (DutyCategory)id).ToList());
        }
    }

    private void DrawEncounterSortOrder()
    {
        var sortOrder = (int)Config.EncounterSortOrder;
        if (Helper.DrawPillRow(SettingHelp.EncounterSortLabel, ref sortOrder, EncounterSortLabels))
        {
            SaveSetting(() => Config.EncounterSortOrder = (EncounterSortOrder)sortOrder);
        }
    }

    private void DrawEncounterTimeDisplay()
    {
        var timeDisplay = (int)Config.EncounterTimeDisplay;
        if (Helper.DrawPillRow(SettingHelp.EncounterTimeLabel, ref timeDisplay, EncounterTimeLabels))
        {
            SaveSetting(() => Config.EncounterTimeDisplay = (EncounterTimeDisplay)timeDisplay);
        }
    }

    private void DrawEncounterSearchType()
    {
        var searchType = Config.EncounterSearchType;
        if (DrawEnumPillRow(SettingHelp.EncounterSearchTypeLabel, ref searchType))
        {
            SaveSetting(() => Config.EncounterSearchType = searchType);
        }
    }

    private void DrawPlayerSortOrder()
    {
        var sortOrder = Config.PlayerSortOrder;
        if (!Helper.DrawEnumPillRow(PlayerSortLabel, ref sortOrder, PlayerSortChoices, PlayerSortHelp))
        {
            return;
        }

        SaveSetting(() => Config.PlayerSortOrder = sortOrder);
        ServiceContext.PlayerCacheService.Resort();
    }

    private void DrawOverrideSeenIcons()
    {
        var value = Config.MatchIconsToSeenLists;
        if (!Helper.Checkbox(OverrideSeenIconsLabel, "OverrideSeenIcons", ref value, true, OverrideSeenIconsHelp))
        {
            return;
        }

        SaveSetting(() => Config.MatchIconsToSeenLists = value);
        ServiceContext.PlayerCacheService.Resort();
    }

    private void DrawTimesSeenFilter()
    {
        DrawTimesSeenSwitch(FilterByTimesSeenLabel, nameof(Config.FilterByTimesSeen), Config.FilterByTimesSeen, value => Config.FilterByTimesSeen = value, FilterByTimesSeenHelp);
        if (!Config.FilterByTimesSeen)
        {
            return;
        }

        DrawTimesSeenNeeded();
        DrawTimesSeenSwitch(FilterByContentLabel, nameof(Config.FilterTimesSeenByContent), Config.FilterTimesSeenByContent, value => Config.FilterTimesSeenByContent = value, FilterByContentHelp);
        if (!Config.FilterTimesSeenByContent)
        {
            return;
        }

        Helper.TextWrapped(ThresholdsNote);
        SeenMinimum.DrawContentRows(ContentRows, SavedMinimum, SaveMinimum);
    }

    private void DrawTimesSeenSwitch(string label, string id, bool value, Action<bool> apply, string help)
    {
        if (Helper.Checkbox(label, id, ref value, true, help))
        {
            SaveContentFilter(() => apply(value));
        }
    }

    private int SavedMinimum(DutyCategory category) => Config.ContentSeenMinimums.GetValueOrDefault(category, PlayerListHiding.UsesDefault);

    private void SaveMinimum(DutyCategory category, int minimum)
    {
        if (minimum == PlayerListHiding.UsesDefault)
        {
            SaveContentFilter(() => Config.ContentSeenMinimums.Remove(category));
        }
        else
        {
            SaveContentFilter(() => Config.ContentSeenMinimums[category] = minimum);
        }
    }

    private void SaveContentFilter(Action apply)
    {
        SaveSetting(apply);
        ServiceContext.PlayerCacheService.Resort();
    }

    private static IEnumerable<DutyCategory> FilterableCategories() => DutyCategories.All
        .Where(category => !NotHideableCategories.Contains(category) && !OverworldHideCategories.Contains(category))
        .Concat(OverworldHideCategories);

    private static string HideCategoryName(DutyCategory category) => category switch
    {
        DutyCategory.HuntTrain => HuntsName,
        DutyCategory.ZoneVisit => PassersbyName,
        _ => DutyCategories.Name(category),
    };

    private void DrawTimesSeenNeeded()
    {
        var minimum = Config.HideSeenFewerThan;
        if (SeenMinimum.Draw(TimesSeenNeededLabel, nameof(Config.HideSeenFewerThan), ref minimum, TimesSeenNeededHelp))
        {
            SaveContentFilter(() => Config.HideSeenFewerThan = minimum);
        }
    }

    private void DrawPageSize()
    {
        var selected = Math.Max(Array.IndexOf(PageSizes, Config.PlayerListPageSize), 0);
        if (Helper.DrawPillRow(PageSizeLabel, ref selected, PageSizeChoices, PageSizeHelp))
        {
            SaveSetting(() => Config.PlayerListPageSize = PageSizes[selected]);
        }
    }

    private void DrawEncounterPageSize()
    {
        var selected = Math.Max(Array.IndexOf(EncounterPageSizes, Config.EncounterListPageSize), 0);
        if (Helper.DrawPillRow(EncounterPageSizeLabel, ref selected, EncounterPageSizeChoices, EncounterPageSizeHelp))
        {
            SaveSetting(() => Config.EncounterListPageSize = EncounterPageSizes[selected]);
        }
    }

    #endregion

    #region Nested Classes

    public delegate void WindowConfigComponent_WindowConfigChangedDelegate();

    #endregion
}
