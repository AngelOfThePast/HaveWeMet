using System.Collections.Generic;
using System.Globalization;
using System.Linq;

namespace HaveWeMet;

public static class SettingHelp
{
    #region Properties

    private static CultureInfo? LoadedCulture { get; set; }
    private static Dictionary<string, string> HelpByLabel { get; set; } = [];

    private static (string Label, string Help)[] Helps =>
    [
        (Language.ShowOpenHaveWeMet, Language.ShowOpenHaveWeMetHelp),
        (Language.TrackPassersby, Language.TrackPassersbyHelp),
        (Language.GroupInteractions, Language.GroupInteractionsHelp),
        (Language.SaveAllInteractions, Language.SaveAllInteractionsHelp),
        (Language.SaveEmotes, Language.SaveEmotesHelp),
        (Language.SaveEmptyZones, Language.SaveEmptyZonesHelp),
        (Language.NameplateMarks, Language.NameplateMarksHelp),
        (Language.PartyFinderButton, Language.PartyFinderButtonHelp),
        (Language.AddPlayers, Language.AddPlayersHelp),
        (Language.AddEncounters, Language.AddEncountersHelp),
        (Language.DefaultGroup, Language.DefaultGroupHelp),
        (Language.RunBackupBeforeDataActions, Language.RunBackupBeforeDataActionsHelp),
        (Language.CombineWindows, Language.CombineWindowsHelp),
        (Language.LockWindowPosition, Language.LockWindowPositionHelp),
        (Language.LockWindowSize, Language.LockWindowSizeHelp),
        (Language.OnlyShowLoggedIn, Language.OnlyShowLoggedInHelp),
        (Language.OptionCtrlNewline, Language.OptionCtrlNewlineHelp),
        (Language.ShowPlayerFilter, Language.ShowPlayerFilterHelp),
        (Language.ShowPlayerCountInFilter, Language.ShowPlayerCountInFilterHelp),
        (Language.ShowSearchBox, Language.ShowSearchBoxHelp),
        (Language.SearchType, Language.SearchTypeHelp),
        (Language.ShowTimesMet, Language.ShowTimesMetHelp),
        (Language.PreserveWindowState, Language.PreserveWindowStateHelp),
        (Language.SyncWithGroup, Language.SyncWithGroupHelp),
        (Language.GroupSeparator, Language.GroupSeparatorHelp),
        (Language.OnlyShowEnabledIcons, Language.OnlyShowEnabledIconsHelp),
        (Language.ShowEncounterFilter, Language.ShowEncounterFilterHelp),
        (Language.ShowEncounterCount, Language.ShowEncounterCountHelp),
        (Language.ShowYourCharacter, Language.ShowYourCharacterHelp),
        (Language.ShowEncounterSearch, Language.ShowEncounterSearchHelp),
        (Language.EncounterSearchType, Language.EncounterSearchTypeHelp),
        (Language.EncounterTime, Language.EncounterTimeHelp),
        (Language.EncounterSort, Language.EncounterSortHelp),
        (Language.UseClearSettings, Language.UseClearSettingsHelp),
        (Language.ClearedGroups, Language.ClearedGroupsHelp),
        (Language.ClearedTags, Language.ClearedTagsHelp),
        (Language.ClearedDutyColor, Language.ClearedDutyColorHelp),
        (Language.ClearedDutyIcon, Language.ClearedDutyIconHelp),
        (Language.ClearedPlayerColor, Language.ClearedPlayerColorHelp),
        (Language.ClearedPlayerIcons, Language.ClearedPlayerIconsHelp),
        (Language.ExcludedDutyTypes, Language.ExcludedDutyTypesHelp),
        (Language.ShowClears, Language.ShowClearsHelp),
        (Language.ShowDeaths, Language.ShowDeathsHelp),
        (Language.TrackCriticalEngagements, Language.TrackCriticalEngagementsHelp),
        (Language.TrackNotoriousMonsters, Language.TrackNotoriousMonstersHelp),
        (Language.ShowKda, Language.ShowKdaHelp),
        (Language.ShowMatchResult, Language.ShowMatchResultHelp),
        (Language.ShowMatchStatistics, Language.ShowMatchStatisticsHelp),
        (Language.ShowMedals, Language.ShowMedalsHelp),
        (Language.SplitModesByMap, Language.SplitModesByMapHelp),
        (Language.Theme, Language.ThemeHelp),
        (Language.Appearance, Language.AppearanceHelp),
        (Language.YearDisplay, Language.YearDisplayHelp),
        (Language.DateOrder, Language.DateOrderHelp),
        (Language.TimeDisplay, Language.TimeDisplayHelp),
        (Language.NameColor, Language.NameColorHelp),
    ];

    #endregion

    #region Answers

    public static string ForPage(ConfigMenuOption page)
    {
        return page switch
        {
            ConfigMenuOption.Window => Language.WindowPageHelp,
            ConfigMenuOption.ContextMenu => Language.ContextMenuPageHelp,
            ConfigMenuOption.PlayerIdentifiers => Language.PlayerIdentifiersPageHelp,
            ConfigMenuOption.PlayerDefaults => Language.PlayerDefaultsPageHelp,
            ConfigMenuOption.WhatCountsAsMeeting => Language.WhatCountsAsMeetingPageHelp,
            ConfigMenuOption.SocialLists => Language.SocialListsPageHelp,
            ConfigMenuOption.Data => Language.DataPageHelp,
            _ => string.Empty,
        };
    }

    public static string? For(string label)
    {
        if (LoadedCulture != LanguageLookup.CurrentCulture)
        {
            LoadedCulture = LanguageLookup.CurrentCulture;
            HelpByLabel = Helps.DistinctBy(h => h.Label)
                               .ToDictionary(h => h.Label, h => h.Help);
        }

        return HelpByLabel.GetValueOrDefault(label);
    }

    #endregion
}
