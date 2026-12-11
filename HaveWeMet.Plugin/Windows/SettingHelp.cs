using HaveWeMet.Resource;

namespace HaveWeMet.Windows;

public static class SettingHelp
{
    public static string? For(string label)
    {
        if (label == Language.ShowOpenHaveWeMet)
            return "Adds a \"Have we met?\" entry to the in-game player right-click menu that opens that player here.";
        if (label == TrackPassersbyLabel)
            return "Saves the people you pass in the overworld outside hunts and FATEs, and the zone visits they were met in. Off by default, because it gets noisy fast.";
        if (label == SaveEmptyZonesLabel)
            return "Keeps zone visits where nobody was saved. Off by default, so a visit with no passersby is deleted when you leave it.";
        if (label == HideOverworldWarningLabel)
            return "Hides the passerby warning at the top of this tab.";
        if (label == PartyFinderButtonLabel)
            return "Shows a \"Have we met?\" button on Party Finder listings that lists the players in that party.";
        if (label == Language.RecentPlayersThreshold)
            return "How many players who have left your area stay in the Recent Players list. Players near you always show.";
        if (label == Language.AddPlayers)
            return "Automatically start tracking players found here.";
        if (label == Language.AddEncounters)
            return "Record an encounter whenever you are in this kind of area with other players.";
        if (label == Language.DefaultCategory)
            return "The group new players from this source are placed in.";
        if (label == Language.RunBackupBeforeDataActions)
            return "Make a backup before running a data action, so a mistake can be undone.";
        if (label == Language.CombineWindows)
            return "Show the player list and details in one window instead of two.";
        if (label == Language.LockWindowPosition)
            return "Stops the window from being moved.";
        if (label == Language.LockWindowSize)
            return "Stops the window from being resized.";
        if (label == Language.OnlyShowLoggedIn)
            return "Hides the window while you are not logged in to a character.";
        if (label == Language.OptionCtrlNewline)
            return "In notes, use CTRL + Enter to start a new line.";
        if (label == Language.ShowPlayerFilter)
            return "Show the filter dropdown above the player list.";
        if (label == Language.ShowPlayerCountInFilter)
            return "Show how many players match each filter.";
        if (label == Language.ShowSearchBox)
            return "Show the search box above the player list.";
        if (label == Language.SearchType)
            return "How the search box matches player names.";
        if (label == Language.ShowCategorySeparator)
            return "Draw a divider between groups in the player list.";
        if (label == ShowTimesMetLabel)
            return "Hovering a player's name in an encounter's player list says how many times you've met them.";
        if (label == PreserveWindowStateLabel)
            return "Reopen the window in the same state the next time the game starts.";
        if (label == Language.SyncWithCategory)
            return "Keep the players in this list in sync with a dynamic group.";
        if (label == Language.NoCategoryPlacement)
            return "Where players without a group appear in the list.";
        if (label == Language.OnlyShowEnabledIcons)
            return "Hide icons that have not been enabled.";
        if (label == Language.NameplateUseColor)
            return "Color the player's nameplate with their list color.";
        if (label == Language.NameplateUseColorIfDead)
            return "Keep the nameplate color while the player is down.";
        if (label == Language.NameplateTitle)
            return "What the nameplate title shows for this player.";
        if (label == Language.ShowInOverworld)
            return "Show the custom nameplate in the overworld.";
        if (label == Language.ShowInContent)
            return "Show the custom nameplate in duties.";
        if (label == Language.ShowInHighEndContent)
            return "Show the custom nameplate in high end duties.";
        if (label == Language.NameChangeAlert)
            return "Alert you when this player changes their name.";
        if (label == Language.WorldTransferAlert)
            return "Alert you when this player moves to another world.";
        if (label == Language.ProximityAlert)
            return "Alert you when this player comes near you.";
        if (label == ShowEncounterFilterLabel)
            return "Show the filter dropdown above the encounter list.";
        if (label == ShowEncounterCountLabel)
            return "Show how many encounters match the filter.";
        if (label == ShowYourCharacterLabel)
            return "Show which of your characters played the encounter, above your job on the encounter page.";
        if (label == ShowEncounterSearchLabel)
            return "Show the search box above the encounter list.";
        if (label == EncounterSearchTypeLabel)
            return "How the search box matches duty names.";
        if (label == EncounterTimeLabel)
            return "What to show above each encounter: nothing, the date and time it happened, or how long ago it was.";
        if (label == EncounterSortLabel)
            return "The order encounters are listed in.";
        if (label == UseClearSettings)
            return "Do things when you complete duties of this kind: add everyone in the duty to groups and tags, give them a name color and icons, and choose how completed duties look. Unmarking a completion does not undo any of it.";
        if (label == ClearedGroups)
            return "Groups everyone in the duty is added to when you complete it.";
        if (label == ClearedTags)
            return "Tags everyone in the duty is given when you complete it.";
        if (label == ClearedDutyColor)
            return "The color completed duties show in the encounter list and duty pages. This applies to past completions too.";
        if (label == ClearedDutyIcon)
            return "The icon shown next to completed duties. This applies to past completions too. Choose No Icon to hide it.";
        if (label == ClearedPlayerColor)
            return "The name color everyone in the duty is given once when you complete it. Changing this later does not change players who already have it.";
        if (label == ClearedPlayerIcons)
            return "Icons everyone in the duty is given once in their list icon slots when you complete it. Changing this later does not change players who already have them. Slots left on No Icon are not changed.";
        if (label == ExcludedDutyTypesLabel)
            return "Duty types that never appear in the encounter list.";
        if (label == ShowClears)
            return "Show whether you completed duties of this kind. Duty completions are always recorded, so turning this on also shows past completions. High end duties always show completions.";
        if (label == ShowDeaths)
            return "Show how many times each player died in duties of this kind on the encounter page. Deaths are always counted, so turning this on also shows past deaths.";
        if (label == TrackCriticalEngagements)
            return "Record critical engagements in field operations, including Castrum Lacus Litore and the Dalriada.";
        if (label == TrackNotoriousMonsters)
            return "Record notorious monsters in Eureka.";
        if (label == ShowKda)
            return "Show each player's kills, deaths and assists on the match page, and their averages on their own page.";
        if (label == ShowMatchResult)
            return "Show whether each match was a win or a loss, as a tag at the end of its row, and the winner, placings and team scores on the match page.";
        if (label == ShowMatchStatistics)
            return "Show the other statistics from the results screen on the match page, such as damage dealt, damage taken, HP restored and each map's own objective.";
        if (label == ShowMedals)
            return "Show the medals players earn in each match, such as Team MVP and Battle Medic, and the button that hides them on a match page.";
        if (label == SplitModesByMap)
            return "Show each mode's maps on a player's duty page. Opening a map lists the matches played on it. When off, opening a mode lists all its matches.";

        return null;
    }

    public const string ShowClears = "Show Duty Completions";
    public const string ShowDeaths = "Show Deaths";
    public const string FieldOpTrackingHelp = "Which players to add in Eureka, Bozja and Occult Crescent. Never adds no one. Party adds only your party. Events adds your party and players at a tracked notorious monster or critical engagement. Instance adds everyone in the zone and at each event.";
    public const string PvpTrackingHelp = "Which players to add in PvP matches. Never adds no one. Party adds only your party. Team adds everyone on your team. Match adds everyone in the match, enemies included.";
    public const string ShowKda = "Show K/D/A";
    public const string ShowMatchResult = "Show Match Result";
    public const string ShowMatchStatistics = "Show Match Statistics";
    public const string ShowMedals = "Show Medals";
    public const string SplitModesByMap = "Split Game Modes by Map";
    public const string TrackCriticalEngagements = "Track Critical Engagements";
    public const string TrackNotoriousMonsters = "Track Notorious Monsters";
    public const string PreserveWindowStateLabel = "Preserve Window State on Next Load";
    public const string ShowTimesMetLabel = "Show Times Met on Hover";
    public const string ShowEncounterFilterLabel = "Show Encounter Filter";
    public const string ShowEncounterCountLabel = "Show Encounter Count in Filter";
    public const string ShowEncounterSearchLabel = "Show Encounter Search Box";
    public const string ShowYourCharacterLabel = "Display Your Character Name";
    public const string EncounterSearchTypeLabel = "Encounter Search Type";
    public const string EncounterTimeLabel = "Time Above Each Encounter";
    public const string EncounterSortLabel = "Sort Order";
    public const string ExcludedDutyTypesLabel = "Duty Types to Exclude";
    public const string UseClearSettings = "Use Duty Completion Settings";
    public const string ClearedGroups = "Completion Groups";
    public const string ClearedTags = "Completion Tags";
    public const string ClearedDutyColor = "Completed Duty Color";
    public const string ClearedPlayerColor = "Completion Player Color";
    public const string ClearedDutyIcon = "Completed Duty Icon";
    public const string ClearedPlayerIcons = "Completion Player Icons";
    public const string PartyFinderButtonLabel = "Add button to Party Finder";
    public const string TrackHuntsLabel = "Track Hunts";
    public const string HuntEncountersLabel = "Encounters";
    public const string ShowInEncountersLabel = "Show in Encounters";
    public const string ShowHuntsInEncountersHelp = "List hunt trains and S ranks in the Encounters list. Pick Hunts in the list's filter to see them either way.";
    public const string ShowFatesInEncountersHelp = "List FATEs in the Encounters list. FATEs aren't saved yet, this is coming later.";
    public const string FateEncountersHelp = "Who FATEs save. None: FATEs aren't tracked. Party: only people in your party. Known Players: your party and people you've met before. All: everyone at the FATE. FATEs aren't saved yet, this is coming later.";
    public const string OverworldZonesLabel = "Zones";
    public const string OverworldZonesHelp = "Where passersby are saved. All Zones: everywhere. All but Cities: everywhere except cities and their inns, where most people idle. Housing wards only: only housing wards and the houses in them, for people who mainly want RP events.";
    public const string HuntEncountersHelp = "Who hunts save. None: only the hunt itself. Party: only people in your party. Known Players: your party and people you've met before. All: everyone at the hunt. Conductors are always saved on trains.";
    public const string TrackHuntsHelp = "A Trains: saves each hunt train you ride as an encounter, with its conductors, its route and everyone at four or more of its marks. S Ranks: saves each S rank you fight as its own event with everyone around it, even during a train. Hunts are saved even when passersby aren't.";
    public const string TrackPassersbyLabel = "Track Passersby";
    public const string HideOverworldWarningLabel = "Hide overworld warning";
    public const string SaveEmptyZonesLabel = "Save empty zones";
    public const string OverworldEncountersLabel = "Encounters";
    public const string OverworldEncountersHelp = "Who gets saved when you meet them in the overworld. Social Lists: your friends and free company mates. Known Players: those, plus anyone you have already met. All: everyone who comes close enough.";
    public const string OverworldCitiesLabel = "Save cities";
    public const string OverworldCitiesHelp = "Saves visits and players in cities and their inns. Cities are where most people idle, so this is off by default.";
    public const string OverworldProximityLabel = "Meeting distance";
    public const string OverworldProximityHelp = "How close someone has to come to you in the overworld before they count as met. Unbounded counts everyone the game shows you.";
    public const string OverworldSeenModeLabel = "Counts towards Times Seen";
    public const string OverworldSeenModeHelp = "None: overworld meetings don't change Times Seen. Separate: they get their own Seen in the overworld count. Combined: they are added to Times Seen. Both: added to Times Seen and also shown on their own.";
}
