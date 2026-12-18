using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;

namespace HaveWeMet;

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
    public event WindowConfigComponent_WindowConfigChangedDelegate? WindowConfigComponentWindowConfigChanged;

    #endregion

    #region Properties

    private static IEnumerable<SeenMinimumRow.ContentRow> ContentRows => FilterableCategories()
        .Select(c => new SeenMinimumRow.ContentRow(c, HideCategoryName(c), DutyCategories.Icon(c)));

    #endregion

    #region Methods

    public override void Draw()
    {
        this.Tabs.Draw(
        [
            new PillTab(Language.General, this.DrawGeneralTab),
            new PillTab(Language.PlayerList, this.DrawPlayerListTab),
            new PillTab(EncounterListTabLabel, this.DrawEncounterListTab),
        ]);
    }

    private void DrawThemeRow()
    {
        var selected = GlassThemes.IndexOf(this.Config.GlassFamily);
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

        this.Config.GlassFamily = GlassThemes.Families[selected];
        ServiceContext.ConfigService.SaveConfig(this.Config);
    }

    private void DrawAppearanceRow()
    {
        var selected = this.Config.GlassLight ? LightIndex : DarkIndex;
        if (Helper.DrawPillRow(SettingHelp.AppearanceLabel, ref selected, AppearanceChoices))
        {
            this.SaveSetting(() => this.Config.GlassLight = selected == LightIndex);
        }
    }

    private static bool DrawEnumPillRow<T>(string label, ref T value) where T : struct, Enum
    {
        return Helper.DrawEnumPillRow(label, ref value, Enum.GetNames<T>().Select(Utils.GetLoc)
                                                                          .ToArray());
    }

    private void DrawGeneralTab()
    {
        using (SettingsSection.Begin(WindowHeading))
        {
            this.DrawWindowLockRows();
        }

        using (SettingsSection.Begin(HoverHeading))
        {
            this.DrawSettingToggle(SettingHelp.ShowTimesMetLabel, this.Config.ShowTimesMetOnHover, value => this.Config.ShowTimesMetOnHover = value);
        }

        using (SettingsSection.Begin(StyleHeading))
        {
            this.DrawThemeRow();
            this.DrawAppearanceRow();
        }

        using (SettingsSection.Begin(DatesHeading))
        {
            this.DrawDateRows();
        }
    }

    private void DrawWindowLockRows()
    {
        var isWindowPositionLocked = this.Config.IsWindowPositionLocked;
        if (Helper.Checkbox(Language.LockWindowPosition, ref isWindowPositionLocked))
        {
            this.Config.IsWindowPositionLocked = isWindowPositionLocked;
            ServiceContext.ConfigService.SaveConfig(this.Config);
            this.WindowConfigComponentWindowConfigChanged?.Invoke();
        }

        var isWindowSizeLocked = this.Config.IsWindowSizeLocked;
        if (Helper.Checkbox(Language.LockWindowSize, ref isWindowSizeLocked))
        {
            this.Config.IsWindowSizeLocked = isWindowSizeLocked;
            ServiceContext.ConfigService.SaveConfig(this.Config);
            this.WindowConfigComponentWindowConfigChanged?.Invoke();
        }

        this.DrawSettingToggle(SettingHelp.PreserveWindowStateLabel, this.Config.PreserveMainWindowState, value => this.Config.PreserveMainWindowState = value);
    }

    private void DrawSettingToggle(string label, bool value, Action<bool> apply)
    {
        if (!Helper.Checkbox(label, ref value))
        {
            return;
        }

        apply(value);
        ServiceContext.ConfigService.SaveConfig(this.Config);
    }

    private void DrawDateRows()
    {
        var yearDisplay = (int)this.Config.DateYearDisplay;
        if (DrawChoiceRow(SettingHelp.YearDisplayLabel, "###DateYearDisplay", ref yearDisplay, EncounterFormat.YearDisplayLabels))
        {
            this.SaveSetting(() => this.Config.DateYearDisplay = (DateYearDisplay)yearDisplay);
        }

        var dateOrder = (int)this.Config.DateOrder;
        if (DrawChoiceRow(SettingHelp.DateOrderLabel, "###DateOrder", ref dateOrder, EncounterFormat.DateOrderLabels))
        {
            this.SaveSetting(() => this.Config.DateOrder = (DateOrder)dateOrder);
        }

        var timeDisplay = (int)this.Config.TimeDisplay;
        if (DrawChoiceRow(SettingHelp.TimeDisplayLabel, "###TimeDisplay", ref timeDisplay, EncounterFormat.TimeDisplayLabels))
        {
            this.SaveSetting(() => this.Config.TimeDisplay = (TimeDisplay)timeDisplay);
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
        ServiceContext.ConfigService.SaveConfig(this.Config);
    }

    private void DrawPlayerListTab()
    {
        using (SettingsSection.Begin(ListHeading))
        {
            this.DrawSettingToggle(SettingHelp.GroupSeparatorLabel, this.Config.ShowCategorySeparator, value => this.Config.ShowCategorySeparator = value);
            this.DrawPlayerSortOrder();
            this.DrawOverrideSeenIcons();
            this.DrawPageSize();
        }

        using (SettingsSection.Begin(SearchHeading))
        {
            this.DrawSettingToggle(Language.ShowSearchBox, this.Config.ShowSearchBox, value => this.Config.ShowSearchBox = value);
            this.DrawPlayerSearchType();
        }

        using (SettingsSection.Begin(FilterHeading))
        {
            this.DrawSettingToggle(Language.ShowPlayerFilter, this.Config.ShowPlayerFilter, value => this.Config.ShowPlayerFilter = value);
            this.DrawSettingToggle(Language.ShowPlayerCountInFilter, this.Config.ShowPlayerCountInFilter, value => this.Config.ShowPlayerCountInFilter = value);
        }

        using (SettingsSection.Begin(TimesSeenHeading))
        {
            this.DrawTimesSeenFilter();
        }
    }

    private void DrawPlayerSearchType()
    {
        var searchType = this.Config.SearchType;
        if (DrawEnumPillRow(Language.SearchType, ref searchType))
        {
            this.SaveSetting(() => this.Config.SearchType = searchType);
        }
    }

    private void DrawEncounterListTab()
    {
        using (SettingsSection.Begin(FilterHeading))
        {
            this.DrawSettingToggle(SettingHelp.ShowEncounterFilterLabel, this.Config.ShowEncounterFilter, value => this.Config.ShowEncounterFilter = value);
            this.DrawSettingToggle(SettingHelp.ShowEncounterCountLabel, this.Config.ShowEncounterCountInFilter, value => this.Config.ShowEncounterCountInFilter = value);
            this.DrawExcludedDutyTypes();
        }

        using (SettingsSection.Begin(SearchHeading))
        {
            this.DrawSettingToggle(SettingHelp.ShowEncounterSearchLabel, this.Config.ShowEncounterSearchBox, value => this.Config.ShowEncounterSearchBox = value);
            this.DrawEncounterSearchType();
        }

        using (SettingsSection.Begin(RowsHeading))
        {
            this.DrawEncounterTimeDisplay();
            this.DrawEncounterSortOrder();
            this.DrawEncounterPageSize();
        }

        using (SettingsSection.Begin(EncounterPageHeading))
        {
            this.DrawSettingToggle(SettingHelp.ShowYourCharacterLabel, this.Config.ShowYourCharacterOnEncounters, value => this.Config.ShowYourCharacterOnEncounters = value);
        }
    }

    private void DrawExcludedDutyTypes()
    {
        var options = DutyCategories.All.Where(c => c != DutyCategory.Interaction)
                                        .Select(c => new Helper.CheckOption((int)c, DutyCategories.Name(c), DutyCategories.Icon(c)))
                                        .ToList();
        var excludedIds = this.Config.ExcludedDutyCategories.Select(c => (int)c)
                                                            .ToList();
        if (Helper.CheckCombo(SettingHelp.ExcludedDutyTypesLabel, options, excludedIds))
        {
            this.SaveSetting(() => this.Config.ExcludedDutyCategories = excludedIds.Select(i => (DutyCategory)i)
                                                                                   .ToList());
        }
    }

    private void DrawEncounterSortOrder()
    {
        var sortOrder = (int)this.Config.EncounterSortOrder;
        if (Helper.DrawPillRow(SettingHelp.EncounterSortLabel, ref sortOrder, EncounterSortLabels))
        {
            this.SaveSetting(() => this.Config.EncounterSortOrder = (EncounterSortOrder)sortOrder);
        }
    }

    private void DrawEncounterTimeDisplay()
    {
        var timeDisplay = (int)this.Config.EncounterTimeDisplay;
        if (Helper.DrawPillRow(SettingHelp.EncounterTimeLabel, ref timeDisplay, EncounterTimeLabels))
        {
            this.SaveSetting(() => this.Config.EncounterTimeDisplay = (EncounterTimeDisplay)timeDisplay);
        }
    }

    private void DrawEncounterSearchType()
    {
        var searchType = this.Config.EncounterSearchType;
        if (DrawEnumPillRow(SettingHelp.EncounterSearchTypeLabel, ref searchType))
        {
            this.SaveSetting(() => this.Config.EncounterSearchType = searchType);
        }
    }

    private void DrawPlayerSortOrder()
    {
        var sortOrder = this.Config.PlayerSortOrder;
        if (!Helper.DrawEnumPillRow(PlayerSortLabel, ref sortOrder, PlayerSortChoices, PlayerSortHelp))
        {
            return;
        }

        this.SaveSetting(() => this.Config.PlayerSortOrder = sortOrder);
        ServiceContext.PlayerCacheService.Resort();
    }

    private void DrawOverrideSeenIcons()
    {
        var value = this.Config.MatchIconsToSeenLists;
        if (!Helper.Checkbox(OverrideSeenIconsLabel, "OverrideSeenIcons", ref value, true, OverrideSeenIconsHelp))
        {
            return;
        }

        this.SaveSetting(() => this.Config.MatchIconsToSeenLists = value);
        ServiceContext.PlayerCacheService.Resort();
    }

    private void DrawTimesSeenFilter()
    {
        this.DrawTimesSeenSwitch(FilterByTimesSeenLabel, nameof(Config.FilterByTimesSeen), this.Config.FilterByTimesSeen, value => this.Config.FilterByTimesSeen = value, FilterByTimesSeenHelp);
        if (!this.Config.FilterByTimesSeen)
        {
            return;
        }

        this.DrawTimesSeenNeeded();
        this.DrawTimesSeenSwitch(FilterByContentLabel, nameof(Config.FilterTimesSeenByContent), this.Config.FilterTimesSeenByContent, value => this.Config.FilterTimesSeenByContent = value, FilterByContentHelp);
        if (!this.Config.FilterTimesSeenByContent)
        {
            return;
        }

        Helper.TextWrapped(ThresholdsNote);
        this.SeenMinimum.DrawContentRows(ContentRows, this.SavedMinimum, this.SaveMinimum);
    }

    private void DrawTimesSeenSwitch(string label, string id, bool value, Action<bool> apply, string help)
    {
        if (Helper.Checkbox(label, id, ref value, true, help))
        {
            this.SaveContentFilter(() => apply(value));
        }
    }

    private int SavedMinimum(DutyCategory category)
    {
        return this.Config.ContentSeenMinimums.GetValueOrDefault(category, PlayerListHiding.UsesDefault);
    }

    private void SaveMinimum(DutyCategory category, int minimum)
    {
        if (minimum == PlayerListHiding.UsesDefault)
        {
            this.SaveContentFilter(() => this.Config.ContentSeenMinimums.Remove(category));
        }
        else
        {
            this.SaveContentFilter(() => this.Config.ContentSeenMinimums[category] = minimum);
        }
    }

    private void SaveContentFilter(Action apply)
    {
        this.SaveSetting(apply);
        ServiceContext.PlayerCacheService.Resort();
    }

    private static IEnumerable<DutyCategory> FilterableCategories()
    {
        return DutyCategories.All
        .Where(c => !NotHideableCategories.Contains(c) &&
                    !OverworldHideCategories.Contains(c))
        .Concat(OverworldHideCategories);
    }

    private static string HideCategoryName(DutyCategory category)
    {
        return category switch
        {
            DutyCategory.HuntTrain => HuntsName,
            DutyCategory.ZoneVisit => PassersbyName,
            _ => DutyCategories.Name(category),
        };
    }

    private void DrawTimesSeenNeeded()
    {
        var minimum = this.Config.HideSeenFewerThan;
        if (this.SeenMinimum.Draw(TimesSeenNeededLabel, nameof(Config.HideSeenFewerThan), ref minimum, TimesSeenNeededHelp))
        {
            this.SaveContentFilter(() => this.Config.HideSeenFewerThan = minimum);
        }
    }

    private void DrawPageSize()
    {
        var selected = Math.Max(Array.IndexOf(PageSizes, this.Config.PlayerListPageSize), 0);
        if (Helper.DrawPillRow(PageSizeLabel, ref selected, PageSizeChoices, PageSizeHelp))
        {
            this.SaveSetting(() => this.Config.PlayerListPageSize = PageSizes[selected]);
        }
    }

    private void DrawEncounterPageSize()
    {
        var selected = Math.Max(Array.IndexOf(EncounterPageSizes, this.Config.EncounterListPageSize), 0);
        if (Helper.DrawPillRow(EncounterPageSizeLabel, ref selected, EncounterPageSizeChoices, EncounterPageSizeHelp))
        {
            this.SaveSetting(() => this.Config.EncounterListPageSize = EncounterPageSizes[selected]);
        }
    }

    #endregion

    #region Nested Classes

    public delegate void WindowConfigComponent_WindowConfigChangedDelegate();

    #endregion
}
