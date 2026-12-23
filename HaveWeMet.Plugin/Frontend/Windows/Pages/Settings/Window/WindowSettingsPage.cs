using System;
using System.Collections.Generic;
using System.Linq;
using Dalamud.Interface.Utility;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;

namespace HaveWeMet;

public class WindowSettingsPage : SettingsScreenBase
{
    #region Fields

    private const string ThemeRowId = "##theme";
    private const float ThemeControlWidth = 200f;
    private const int DarkIndex = 0;
    private const int LightIndex = 1;
    private const int DateChoiceWidth = 200;

    #endregion

    #region Properties

    private static string[] PlayerSortChoices => [Language.SortAToZ, Language.SortRecentlySeen, Language.SortMostSeen];

    private static DutyCategory[] OverworldHideCategories { get; } = [DutyCategory.HuntTrain, DutyCategory.Fate, DutyCategory.Interaction, DutyCategory.ZoneVisit];
    private static DutyCategory[] NotHideableCategories { get; } = [DutyCategory.Other];
    private SeenMinimumRow MinimumRows { get; } = new();
    private static int[] PageSizes { get; } = [100, 200, 300, 500, 1000, 0];
    private static int[] EncounterPageSizes { get; } = [50, 100, 150, 250, 0];
    private TabSelector Tabs { get; } = new("WindowTabs");

    private static string[] AppearanceChoices => [Language.Dark, Language.Light];

    private static string[] EncounterSortLabels => [Language.NewestFirst, Language.OldestFirst, Language.Alphabetical, Language.FavoritesFirst, Language.HatedFirst];

    private static string[] EncounterTimeLabels => [Language.HiddenTime, Language.DateAndTime, Language.TimeAgoChoice];

    #endregion

    #region Events

    public event Action? OnWindowConfigChanged;

    #endregion

    #region Drawing

    public override void Draw()
    {
        this.Tabs.Draw(
        [
            new TabOption(Language.General, this.DrawGeneralTab),
            new TabOption(Language.PlayerList, this.DrawPlayerListTab),
            new TabOption(Language.EncounterListSettings, this.DrawEncounterListTab),
        ]);
    }

    private void DrawGeneralTab()
    {
        using (SettingsSection.Begin(Language.WindowSettings))
        {
            var isWindowPositionLocked = this.Config.IsWindowPositionLocked;
            if (SettingControls.ToggleRow(Language.LockWindowPosition, ref isWindowPositionLocked))
            {
                this.Config.IsWindowPositionLocked = isWindowPositionLocked;
                this.SaveConfig();
                this.OnWindowConfigChanged?.Invoke();
            }

            var isWindowSizeLocked = this.Config.IsWindowSizeLocked;
            if (SettingControls.ToggleRow(Language.LockWindowSize, ref isWindowSizeLocked))
            {
                this.Config.IsWindowSizeLocked = isWindowSizeLocked;
                this.SaveConfig();
                this.OnWindowConfigChanged?.Invoke();
            }

            this.DrawSettingToggle(Language.PreserveWindowState, this.Config.PreserveMainWindowState, v => this.Config.PreserveMainWindowState = v);
        }

        using (SettingsSection.Begin(Language.HoverText))
        {
            this.DrawSettingToggle(Language.ShowTimesMet, this.Config.ShowTimesMetOnHover, v => this.Config.ShowTimesMetOnHover = v);
        }

        using (SettingsSection.Begin(Language.Style))
        {
            this.DrawThemeRow();

            var selected = this.Config.GlassLight ? LightIndex : DarkIndex;
            if (SettingControls.PillRow(Language.Appearance, ref selected, AppearanceChoices))
            {
                this.Config.GlassLight = selected == LightIndex;
                this.SaveConfig();
            }
        }

        using (SettingsSection.Begin(Language.DatesAndTimes))
        {
            var yearDisplay = (int)this.Config.DateYearDisplay;
            if (DrawChoiceRow(Language.YearDisplay, "###DateYearDisplay", ref yearDisplay, EncounterFormat.YearDisplayLabels))
            {
                this.Config.DateYearDisplay = (DateYearDisplay)yearDisplay;
                this.SaveConfig();
            }

            var dateOrder = (int)this.Config.DateOrder;
            if (DrawChoiceRow(Language.DateOrder, "###DateOrder", ref dateOrder, EncounterFormat.DateOrderLabels))
            {
                this.Config.DateOrder = (DateOrder)dateOrder;
                this.SaveConfig();
            }

            var timeDisplay = (int)this.Config.TimeDisplay;
            if (DrawChoiceRow(Language.TimeDisplay, "###TimeDisplay", ref timeDisplay, EncounterFormat.TimeDisplayLabels))
            {
                this.Config.TimeDisplay = (TimeDisplay)timeDisplay;
                this.SaveConfig();
            }
        }
    }

    private void DrawThemeRow()
    {
        var selected = GlassThemes.IndexOf(this.Config.GlassFamily);
        var rowMin = ImGui.GetCursorScreenPos();
        var rowWidth = ImGui.GetContentRegionAvail().X;
        Gw.BeginRow(Language.Theme, default, ThemeRowId);
        ImGui.SetNextItemWidth(ThemeControlWidth * ImGuiHelpers.GlobalScale);
        ImGui.PushID(ThemeRowId);
        var isChanged = GlassControls.ComboBox(ref selected, GlassThemes.FamilyLabels);
        ImGui.PopID();
        Gw.EndRow();
        SettingRow.ShowHelp(Language.Theme, rowMin, rowWidth);

        if (isChanged)
        {
            this.Config.GlassFamily = GlassThemes.Families[selected];
            this.SaveConfig();
        }
    }

    private void DrawPlayerListTab()
    {
        using (SettingsSection.Begin(Language.List))
        {
            this.DrawSettingToggle(Language.GroupSeparator, this.Config.ShowCategorySeparator, v => this.Config.ShowCategorySeparator = v);

            var sortOrder = this.Config.PlayerSortOrder;
            if (SettingControls.EnumPillRow(Language.SortPlayers, ref sortOrder, PlayerSortChoices, Language.SortPlayersHelp))
            {
                this.Config.PlayerSortOrder = sortOrder;
                this.SaveAndResort();
            }

            this.DrawMatchIconsToSeenLists();

            var selected = Math.Max(Array.IndexOf(PageSizes, this.Config.PlayerListPageSize), 0);
            if (SettingControls.PillRow(Language.PlayersPerPage, ref selected, PageSizeNames(PageSizes), Language.PlayersPerPageHelp))
            {
                this.Config.PlayerListPageSize = PageSizes[selected];
                this.SaveConfig();
            }
        }

        using (SettingsSection.Begin(Language.Search))
        {
            this.DrawSettingToggle(Language.ShowSearchBox, this.Config.ShowSearchBox, v => this.Config.ShowSearchBox = v);

            var playerSearchType = this.Config.SearchType;
            if (DrawEnumPillRow(Language.SearchType, ref playerSearchType))
            {
                this.Config.SearchType = playerSearchType;
                this.SaveConfig();
            }
        }

        using (SettingsSection.Begin(Language.Filter))
        {
            this.DrawSettingToggle(Language.ShowPlayerFilter, this.Config.ShowPlayerFilter, v => this.Config.ShowPlayerFilter = v);
            this.DrawSettingToggle(Language.ShowPlayerCountInFilter, this.Config.ShowPlayerCountInFilter, v => this.Config.ShowPlayerCountInFilter = v);
        }

        using (SettingsSection.Begin(Language.TimesSeenFilter))
        {
            this.DrawTimesSeenSwitch(Language.FilterByTimesSeen, nameof(Config.FilterByTimesSeen), this.Config.FilterByTimesSeen, v => this.Config.FilterByTimesSeen = v, Language.FilterByTimesSeenHelp);
            if (this.Config.FilterByTimesSeen)
            {
                var minimum = this.Config.HideSeenFewerThan;
                if (this.MinimumRows.Draw(Language.TimesSeenNeeded, nameof(Config.HideSeenFewerThan), ref minimum, Language.TimesSeenNeededHelp))
                {
                    this.Config.HideSeenFewerThan = minimum;
                    this.SaveAndResort();
                }

                this.DrawTimesSeenSwitch(Language.TimesSeenByContent, nameof(Config.FilterTimesSeenByContent), this.Config.FilterTimesSeenByContent, v => this.Config.FilterTimesSeenByContent = v, Language.TimesSeenByContentHelp);
                if (this.Config.FilterTimesSeenByContent)
                {
                    PanelText.Wrapped(Language.TimesSeenByContentNote);
                    var changedMinimum = this.MinimumRows.DrawContentRows(this.ContentMinimums());
                    if (changedMinimum != null)
                    {
                        this.SaveMinimum(changedMinimum.Value);
                    }
                }
            }
        }
    }

    private void DrawEncounterListTab()
    {
        using (SettingsSection.Begin(Language.Filter))
        {
            this.DrawSettingToggle(Language.ShowEncounterFilter, this.Config.ShowEncounterFilter, v => this.Config.ShowEncounterFilter = v);
            this.DrawSettingToggle(Language.ShowEncounterCount, this.Config.ShowEncounterCountInFilter, v => this.Config.ShowEncounterCountInFilter = v);

            var options = DutyCategories.All.Where(c => c != DutyCategory.Interaction)
                                            .Select(c => new DropdownOption((int)c, DutyCategories.Name(c), DutyCategories.Icon(c)))
                                            .ToList();
            var excludedIds = this.Config.ExcludedDutyCategories.Select(c => (int)c)
                                                                .ToList();
            if (Dropdown.DrawCheckRow(Language.ExcludedDutyTypes, options, excludedIds))
            {
                this.Config.ExcludedDutyCategories = excludedIds.Select(i => (DutyCategory)i)
                                                                .ToList();
                this.SaveConfig();
            }
        }

        using (SettingsSection.Begin(Language.Search))
        {
            this.DrawSettingToggle(Language.ShowEncounterSearch, this.Config.ShowEncounterSearchBox, v => this.Config.ShowEncounterSearchBox = v);

            var encounterSearchType = this.Config.EncounterSearchType;
            if (DrawEnumPillRow(Language.EncounterSearchType, ref encounterSearchType))
            {
                this.Config.EncounterSearchType = encounterSearchType;
                this.SaveConfig();
            }
        }

        using (SettingsSection.Begin(Language.ListRows))
        {
            var timeDisplay = (int)this.Config.EncounterTimeDisplay;
            if (SettingControls.PillRow(Language.EncounterTime, ref timeDisplay, EncounterTimeLabels))
            {
                this.Config.EncounterTimeDisplay = (EncounterTimeDisplay)timeDisplay;
                this.SaveConfig();
            }

            var sortOrder = (int)this.Config.EncounterSortOrder;
            if (SettingControls.PillRow(Language.EncounterSort, ref sortOrder, EncounterSortLabels))
            {
                this.Config.EncounterSortOrder = (EncounterSortOrder)sortOrder;
                this.SaveConfig();
            }

            var selected = Math.Max(Array.IndexOf(EncounterPageSizes, this.Config.EncounterListPageSize), 0);
            if (SettingControls.PillRow(Language.EncountersPerPage, ref selected, PageSizeNames(EncounterPageSizes), Language.EncountersPerPageHelp))
            {
                this.Config.EncounterListPageSize = EncounterPageSizes[selected];
                this.SaveConfig();
            }
        }

        using (SettingsSection.Begin(Language.EncounterPage))
        {
            this.DrawSettingToggle(Language.ShowYourCharacter, this.Config.ShowYourCharacterOnEncounters, v => this.Config.ShowYourCharacterOnEncounters = v);
        }
    }

    private void DrawMatchIconsToSeenLists()
    {
        var matchesIcons = this.Config.MatchIconsToSeenLists;
        if (SettingControls.ToggleRow(Language.MatchIconsToSeenLists, ref matchesIcons, "OverrideSeenIcons", Language.MatchIconsToSeenListsHelp))
        {
            this.Config.MatchIconsToSeenLists = matchesIcons;
            this.SaveAndResort();
        }
    }

    private void DrawTimesSeenSwitch(string label, string control_id, bool is_on, Action<bool> apply, string help)
    {
        if (SettingControls.ToggleRow(label, ref is_on, control_id, help))
        {
            apply(is_on);
            this.SaveAndResort();
        }
    }

    private void DrawSettingToggle(string label, bool is_on, Action<bool> apply)
    {
        if (SettingControls.ToggleRow(label, ref is_on))
        {
            apply(is_on);
            this.SaveConfig();
        }
    }

    private static bool DrawChoiceRow(string label, string control_id, ref int selected, string[] choices)
    {
        using var rowScope = SettingRow.Begin(label, $"{control_id}_Row");
        return Dropdown.Draw(control_id, ref selected, choices, DateChoiceWidth);
    }

    private static bool DrawEnumPillRow<T>(string label, ref T chosen_value) where T : struct, Enum
    {
        var choices = Enum.GetNames<T>().Select(LanguageLookup.TextOf)
                                        .ToArray();
        return SettingControls.EnumPillRow(label, ref chosen_value, choices);
    }

    private static string[] PageSizeNames(int[] page_sizes)
    {
        return page_sizes.Select(s => s == 0 ? Language.All : s.ToString())
                         .ToArray();
    }

    #endregion

    #region Actions

    private static string HideCategoryName(DutyCategory category)
    {
        return category switch
        {
            DutyCategory.HuntTrain => Language.Hunts,
            DutyCategory.ZoneVisit => Language.Passersby,
            _ => DutyCategories.Name(category),
        };
    }

    private void SaveMinimum(SeenMinimumRow.ContentMinimum changed_minimum)
    {
        if (changed_minimum.Minimum == SeenMinimum.UsesDefault)
        {
            this.Config.ContentSeenMinimums.Remove(changed_minimum.Category);
        }
        else
        {
            this.Config.ContentSeenMinimums[changed_minimum.Category] = changed_minimum.Minimum;
        }

        this.SaveAndResort();
    }

    private void SaveAndResort()
    {
        this.SaveConfig();
        ServiceContext.PlayerCacheService.Resort();
    }

    private void SaveConfig() => ServiceContext.ConfigService.SaveConfig(this.Config);

    #endregion

    #region Helpers

    private IEnumerable<SeenMinimumRow.ContentMinimum> ContentMinimums()
    {
        return DutyCategories.All.Where(c => !NotHideableCategories.Contains(c) && !OverworldHideCategories.Contains(c))
                                 .Concat(OverworldHideCategories)
                                 .Select(c => new SeenMinimumRow.ContentMinimum(c, HideCategoryName(c), DutyCategories.Icon(c), this.Config.ContentSeenMinimums.GetValueOrDefault(c, SeenMinimum.UsesDefault)));
    }

    #endregion
}
