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
        if (label == Language.PreserveMainWindowState)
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
        if (label == TrackClears)
            return "Keep track of whether you cleared duties of this kind.";

        return null;
    }

    public const string TrackClears = "Track Clears";
    public const string PartyFinderButtonLabel = "Add button to Party Finder";
}
