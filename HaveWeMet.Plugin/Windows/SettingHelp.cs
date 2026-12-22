
namespace HaveWeMet;

public static class SettingHelp
{
    #region Methods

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
        if (label == Language.ShowOpenHaveWeMet)
        {
            return Language.ShowOpenHaveWeMetHelp;
        }

        if (label == Language.TrackPassersby)
        {
            return Language.TrackPassersbyHelp;
        }

        if (label == Language.GroupInteractions)
        {
            return Language.GroupInteractionsHelp;
        }

        if (label == Language.SaveAllInteractions)
        {
            return Language.SaveAllInteractionsHelp;
        }

        if (label == Language.SaveEmotes)
        {
            return Language.SaveEmotesHelp;
        }

        if (label == Language.SaveEmptyZones)
        {
            return Language.SaveEmptyZonesHelp;
        }

        if (label == Language.NameplateMarks)
        {
            return Language.NameplateMarksHelp;
        }

        if (label == Language.PartyFinderButton)
        {
            return Language.PartyFinderButtonHelp;
        }

        if (label == Language.AddPlayers)
        {
            return Language.AddPlayersHelp;
        }

        if (label == Language.AddEncounters)
        {
            return Language.AddEncountersHelp;
        }

        if (label == Language.DefaultCategory)
        {
            return Language.DefaultCategoryHelp;
        }

        if (label == Language.RunBackupBeforeDataActions)
        {
            return Language.RunBackupBeforeDataActionsHelp;
        }

        if (label == Language.CombineWindows)
        {
            return Language.CombineWindowsHelp;
        }

        if (label == Language.LockWindowPosition)
        {
            return Language.LockWindowPositionHelp;
        }

        if (label == Language.LockWindowSize)
        {
            return Language.LockWindowSizeHelp;
        }

        if (label == Language.OnlyShowLoggedIn)
        {
            return Language.OnlyShowLoggedInHelp;
        }

        if (label == Language.OptionCtrlNewline)
        {
            return Language.OptionCtrlNewlineHelp;
        }

        if (label == Language.ShowPlayerFilter)
        {
            return Language.ShowPlayerFilterHelp;
        }

        if (label == Language.ShowPlayerCountInFilter)
        {
            return Language.ShowPlayerCountInFilterHelp;
        }

        if (label == Language.ShowSearchBox)
        {
            return Language.ShowSearchBoxHelp;
        }

        if (label == Language.SearchType)
        {
            return Language.SearchTypeHelp;
        }

        if (label == Language.ShowTimesMet)
        {
            return Language.ShowTimesMetHelp;
        }

        if (label == Language.PreserveWindowState)
        {
            return Language.PreserveWindowStateHelp;
        }

        if (label == Language.SyncWithCategory)
        {
            return Language.SyncWithCategoryHelp;
        }

        if (label == Language.GroupSeparator)
        {
            return Language.GroupSeparatorHelp;
        }

        if (label == Language.OnlyShowEnabledIcons)
        {
            return Language.OnlyShowEnabledIconsHelp;
        }

        if (label == Language.ShowEncounterFilter)
        {
            return Language.ShowEncounterFilterHelp;
        }

        if (label == Language.ShowEncounterCount)
        {
            return Language.ShowEncounterCountHelp;
        }

        if (label == Language.ShowYourCharacter)
        {
            return Language.ShowYourCharacterHelp;
        }

        if (label == Language.ShowEncounterSearch)
        {
            return Language.ShowEncounterSearchHelp;
        }

        if (label == Language.EncounterSearchType)
        {
            return Language.EncounterSearchTypeHelp;
        }

        if (label == Language.EncounterTime)
        {
            return Language.EncounterTimeHelp;
        }

        if (label == Language.EncounterSort)
        {
            return Language.EncounterSortHelp;
        }

        if (label == Language.UseClearSettings)
        {
            return Language.UseClearSettingsHelp;
        }

        if (label == Language.ClearedGroups)
        {
            return Language.ClearedGroupsHelp;
        }

        if (label == Language.ClearedTags)
        {
            return Language.ClearedTagsHelp;
        }

        if (label == Language.ClearedDutyColor)
        {
            return Language.ClearedDutyColorHelp;
        }

        if (label == Language.ClearedDutyIcon)
        {
            return Language.ClearedDutyIconHelp;
        }

        if (label == Language.ClearedPlayerColor)
        {
            return Language.ClearedPlayerColorHelp;
        }

        if (label == Language.ClearedPlayerIcons)
        {
            return Language.ClearedPlayerIconsHelp;
        }

        if (label == Language.ExcludedDutyTypes)
        {
            return Language.ExcludedDutyTypesHelp;
        }

        if (label == Language.ShowClears)
        {
            return Language.ShowClearsHelp;
        }

        if (label == Language.ShowDeaths)
        {
            return Language.ShowDeathsHelp;
        }

        if (label == Language.TrackCriticalEngagements)
        {
            return Language.TrackCriticalEngagementsHelp;
        }

        if (label == Language.TrackNotoriousMonsters)
        {
            return Language.TrackNotoriousMonstersHelp;
        }

        if (label == Language.ShowKda)
        {
            return Language.ShowKdaHelp;
        }

        if (label == Language.ShowMatchResult)
        {
            return Language.ShowMatchResultHelp;
        }

        if (label == Language.ShowMatchStatistics)
        {
            return Language.ShowMatchStatisticsHelp;
        }

        if (label == Language.ShowMedals)
        {
            return Language.ShowMedalsHelp;
        }

        if (label == Language.SplitModesByMap)
        {
            return Language.SplitModesByMapHelp;
        }

        if (label == Language.Theme)
        {
            return Language.ThemeHelp;
        }

        if (label == Language.Appearance)
        {
            return Language.AppearanceHelp;
        }

        if (label == Language.YearDisplay)
        {
            return Language.YearDisplayHelp;
        }

        if (label == Language.DateOrder)
        {
            return Language.DateOrderHelp;
        }

        if (label == Language.TimeDisplay)
        {
            return Language.TimeDisplayHelp;
        }

        if (label == Language.NameColor)
        {
            return Language.NameColorHelp;
        }

        return null;
    }

    #endregion
}
