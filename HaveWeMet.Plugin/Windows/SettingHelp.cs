using HaveWeMet.Resource;

namespace HaveWeMet.Windows;

public static class SettingHelp
{
    public static string? For(string label)
    {
        if (label == Language.ShowOpenHaveWeMet)
            return "Adds a \"Have we met?\" entry to the in-game player right-click menu that opens that player here.";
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
        if (label == ClearedColorLabel)
            return "The text color for cleared encounters in the encounter list and duty pages.";
        if (label == ClearedIconLabel)
            return "The icon shown next to cleared encounters. Choose No Icon to hide it.";
        if (label == ExcludedDutyTypesLabel)
            return "Duty types that never appear in the encounter list.";
        if (label == TrackClears)
            return "Keep track of whether you cleared duties of this kind.";
        if (label == TrackDeaths)
            return "Count how many times each player dies in duties of this kind and show it on the encounter page.";
        if (label == FieldOpTracking)
            return "Who to record in Eureka, Bozja and Occult Crescent. Party records only your party. Events records only players at a tracked FATE, notorious monster or critical engagement. Instance records everyone in the zone and at each event.";
        if (label == TrackCriticalEngagements)
            return "Record critical engagements in field operations, including Castrum Lacus Litore and the Dalriada.";
        if (label == TrackFates)
            return "Record FATEs and skirmishes in field operations.";
        if (label == TrackNotoriousMonsters)
            return "Record notorious monsters in Eureka.";

        return null;
    }

    public const string TrackClears = "Track Clears";
    public const string TrackDeaths = "Track Deaths";
    public const string FieldOpTracking = "Track";
    public const string TrackCriticalEngagements = "Track Critical Engagements";
    public const string TrackFates = "Track FATEs";
    public const string TrackNotoriousMonsters = "Track Notorious Monsters";
    public const string PreserveWindowStateLabel = "Preserve Window State on Next Load";
    public const string ShowEncounterFilterLabel = "Show Encounter Filter";
    public const string ShowEncounterCountLabel = "Show Encounter Count in Filter";
    public const string ShowEncounterSearchLabel = "Show Encounter Search Box";
    public const string ShowYourCharacterLabel = "Display Your Character Name";
    public const string EncounterSearchTypeLabel = "Encounter Search Type";
    public const string EncounterTimeLabel = "Time Above Each Encounter";
    public const string EncounterSortLabel = "Sort Order";
    public const string ExcludedDutyTypesLabel = "Duty Types to Exclude";
    public const string ClearedColorLabel = "Cleared Color";
    public const string ClearedIconLabel = "Cleared Icon";
    public const string PartyFinderButtonLabel = "Add button to Party Finder";
}
