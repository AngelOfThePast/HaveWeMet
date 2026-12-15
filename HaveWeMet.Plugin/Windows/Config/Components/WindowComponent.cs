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
    private const string PlayerSortLabel = "Sort Players";
    private const string PlayerSortHelp = "How the player list is ordered within each group. The Recently Seen and Most Seen lists keep their own order.";
    private static readonly string[] PlayerSortChoices = ["A to Z", "Recently seen", "Most seen"];
    private const string OverrideSeenIconsLabel = "Match Icons to Seen Lists";
    private const string OverrideSeenIconsHelp = "In Recently Seen, job and duty type icons show what each player did last. In Most Seen, they show what each player does most. Other lists keep your icon settings.";
    private const string HideSeenOnlyLabel = "Hide Players Seen Only In";
    private const string HideSeenOnlyHelp = "Hides players you have only ever met in the checked content. Anyone you also met somewhere unchecked stays. The filter button beside the player list dropdown shows everyone again.";
    private const string HuntsName = "Hunts";
    private const string PassersbyName = "Passersby";
    private const uint EmoteIconId = 9;
    private const uint FateIconId = 61809;
    private static readonly DutyCategory[] OverworldHideCategories = [DutyCategory.HuntTrain, DutyCategory.Fate, DutyCategory.Interaction, DutyCategory.ZoneVisit];
    private const string HideSeenFewerLabel = "Hide Players Seen Fewer Than";
    private const string HideSeenFewerHelp = "Hides players you have seen fewer times than this. The filter button beside the player list dropdown shows everyone again.";
    private static readonly DutyCategory[] NotHideableCategories = [DutyCategory.Other];
    private static readonly int[] SeenMinimums = [1, 2, 3, 5, 10, 25];
    private static readonly string[] SeenMinimumChoices = ["Off", "2", "3", "5", "10", "25"];
    private const string PageSizeLabel = "Players per Page";
    private const string PageSizeHelp = "Splits the player list into pages of this many players, with page buttons under the list. All shows one long list.";
    private static readonly int[] PageSizes = [100, 200, 300, 500, 1000, 0];
    private static readonly string[] PageSizeChoices = ["100", "200", "300", "500", "1000", "All"];
    private const string ThemeLabel = "Theme";
    private const string AppearanceLabel = "Appearance";
    private const string ThemeRowId = "##theme";
    private const float ThemeControlWidth = 200f;
    private const int DarkIndex = 0;
    private const int LightIndex = 1;

    private const string EncounterListTabLabel = "Encounter List";
    private const string FilterHeading = "Filter";
    private const string SearchHeading = "Search";
    private const string ListHeading = "List";
    private const string RowsHeading = "Rows";
    private const string EncounterPageHeading = "Encounter page";

    private const string WindowHeading = "Window";
    private const string StyleHeading = "Style";
    private const string DatesHeading = "Dates and times";
    private const string HoverHeading = "Hover text";
    private const string YearDisplayLabel = "Year";
    private const string DateOrderLabel = "Date format";
    private const string TimeDisplayLabel = "Time format";
    private const int DateChoiceWidth = 200;

    private readonly PillTabs Tabs = new("WindowTabs");

    private static readonly string[] AppearanceChoices = ["Dark", "Light"];
    private static readonly string[] EncounterSortLabels = ["Newest first", "Oldest first", "Alphabetical", "Favorites first", "Hated first"];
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
        if (Helper.DrawPillRow(AppearanceLabel, ref selected, AppearanceChoices))
            SaveSetting(() => Config.GlassLight = selected == LightIndex);
    }

    private static bool DrawEnumPillRow<T>(string label, ref T value) where T : struct, Enum =>
        Helper.DrawEnumPillRow(label, ref value, Enum.GetNames<T>().Select(Utils.GetLoc).ToArray());

    private void DrawGeneralTab()
    {
        using (SettingsSection.Begin(WindowHeading))
            DrawWindowLockRows();

        using (SettingsSection.Begin(HoverHeading))
            DrawSettingToggle(SettingHelp.ShowTimesMetLabel, Config.ShowTimesMetOnHover, value => Config.ShowTimesMetOnHover = value);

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
        using (SettingsSection.Begin(ListHeading))
        {
            DrawSettingToggle(Language.ShowCategorySeparator, Config.ShowCategorySeparator, value => Config.ShowCategorySeparator = value);
            DrawNoGroupPlacement();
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
            DrawHiddenSeenOnlyCategories();
            DrawHideSeenFewerThan();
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

        using (SettingsSection.Begin(EncounterPageHeading))
            DrawSettingToggle(SettingHelp.ShowYourCharacterLabel, Config.ShowYourCharacterOnEncounters, value => Config.ShowYourCharacterOnEncounters = value);
    }

    private void DrawExcludedDutyTypes()
    {
        var options = DutyCategories.All.Where(category => category != DutyCategory.Interaction).Select(category => new Helper.CheckOption((int)category, DutyCategories.Name(category), DutyCategories.Icon(category))).ToList();
        var excludedIds = Config.ExcludedDutyCategories.Select(category => (int)category).ToList();
        if (Helper.CheckCombo(SettingHelp.ExcludedDutyTypesLabel, options, excludedIds))
            SaveSetting(() => Config.ExcludedDutyCategories = excludedIds.Select(id => (DutyCategory)id).ToList());
    }

    private void DrawEncounterSortOrder()
    {
        var sortOrder = (int)Config.EncounterSortOrder;
        if (Helper.DrawPillRow(SettingHelp.EncounterSortLabel, ref sortOrder, EncounterSortLabels))
            SaveSetting(() => Config.EncounterSortOrder = (EncounterSortOrder)sortOrder);
    }

    private void DrawEncounterTimeDisplay()
    {
        var timeDisplay = (int)Config.EncounterTimeDisplay;
        if (Helper.DrawPillRow(SettingHelp.EncounterTimeLabel, ref timeDisplay, EncounterTimeLabels))
            SaveSetting(() => Config.EncounterTimeDisplay = (EncounterTimeDisplay)timeDisplay);
    }

    private void DrawEncounterSearchType()
    {
        var searchType = Config.EncounterSearchType;
        if (DrawEnumPillRow(SettingHelp.EncounterSearchTypeLabel, ref searchType))
            SaveSetting(() => Config.EncounterSearchType = searchType);
    }

    private void DrawPlayerSortOrder()
    {
        var sortOrder = Config.PlayerSortOrder;
        if (!Helper.DrawEnumPillRow(PlayerSortLabel, ref sortOrder, PlayerSortChoices, PlayerSortHelp))
            return;

        SaveSetting(() => Config.PlayerSortOrder = sortOrder);
        ServiceContext.PlayerCacheService.Resort();
    }

    private void DrawOverrideSeenIcons()
    {
        var value = Config.OverrideSeenListIcons;
        if (!Helper.Checkbox(OverrideSeenIconsLabel, "OverrideSeenIcons", ref value, true, OverrideSeenIconsHelp))
            return;

        SaveSetting(() => Config.OverrideSeenListIcons = value);
        ServiceContext.PlayerCacheService.Resort();
    }

    private void DrawHiddenSeenOnlyCategories()
    {
        var options = DutyCategories.All
            .Where(category => !NotHideableCategories.Contains(category) && !OverworldHideCategories.Contains(category))
            .Concat(OverworldHideCategories)
            .Select(category => new Helper.CheckOption((int)category, HideCategoryName(category), HideCategoryIcon(category)))
            .ToList();
        var hiddenIds = Config.HiddenSeenOnlyCategories.Select(category => (int)category).ToList();
        if (Helper.CheckCombo(HideSeenOnlyLabel, options, hiddenIds, HideSeenOnlyHelp))
        {
            SaveSetting(() => Config.HiddenSeenOnlyCategories = hiddenIds.Select(id => (DutyCategory)id).ToList());
            ServiceContext.PlayerCacheService.Resort();
        }
    }

    private static string HideCategoryName(DutyCategory category) => category switch
    {
        DutyCategory.HuntTrain => HuntsName,
        DutyCategory.ZoneVisit => PassersbyName,
        _ => DutyCategories.Name(category),
    };

    private static TagIconChoice HideCategoryIcon(DutyCategory category) => category switch
    {
        DutyCategory.HuntTrain => new TagIconChoice(TagIconType.Game, HuntTrainLabel.HuntIconId),
        DutyCategory.Fate => new TagIconChoice(TagIconType.Game, FateIconId),
        DutyCategory.Interaction => new TagIconChoice(TagIconType.Game, EmoteIconId),
        DutyCategory.ZoneVisit => new TagIconChoice(TagIconType.Uld, UldIcon.Travel),
        _ => DutyCategories.Icon(category),
    };

    private void DrawHideSeenFewerThan()
    {
        var selected = Math.Max(Array.IndexOf(SeenMinimums, Config.HideSeenFewerThan), 0);
        if (Helper.DrawPillRow(HideSeenFewerLabel, ref selected, SeenMinimumChoices, HideSeenFewerHelp))
        {
            SaveSetting(() => Config.HideSeenFewerThan = SeenMinimums[selected]);
            ServiceContext.PlayerCacheService.Resort();
        }
    }

    private void DrawPageSize()
    {
        var selected = Math.Max(Array.IndexOf(PageSizes, Config.PlayerListPageSize), 0);
        if (Helper.DrawPillRow(PageSizeLabel, ref selected, PageSizeChoices, PageSizeHelp))
            SaveSetting(() => Config.PlayerListPageSize = PageSizes[selected]);
    }
}
