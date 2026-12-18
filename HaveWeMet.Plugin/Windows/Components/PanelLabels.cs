namespace HaveWeMet;

public static class PanelLabels
{
    #region Fields

    public const string BackToDuties = "Back to duties";
    public const string BackToDutiesTooltip = "Return to this player's duty list.";
    public const string BackToPlayer = "Back to player";
    public const string BackToPlayerTooltip = "Return to the player you opened this encounter from.";
    public const string ReturnToEncounter = "Return to encounter";
    public const string ReturnToEncounterTooltip = "Go back to the encounter you opened this player from.";
    public const string TimesSeenInDuty = "Times Seen in Duty";
    public const string TimesMetInOverworld = "Times Met in Overworld";
    public const string DutyCompletions = "Duty Completions";
    public const string Date = "Date";
    public const string TimeAgo = "Ago";
    public const string Class = "Class";
    public const string Result = "Result";
    public const string Pulls = "Pulls";
    public const string Deaths = "Deaths";
    public const string YourDeaths = "Your Deaths";
    public const string Character = "Character";
    public const string Cleared = "Completed";
    public const string NotCleared = "Not completed";
    public const string MarkAsCleared = "Mark as completed";
    public const string MarkAsNotCleared = "Mark as not completed";
    public const string DeleteForThisPlayer = "Delete (this player only)";
    public const string DeleteForEveryone = "Delete for everyone in this encounter";
    public const string DeleteEncounter = "Delete encounter";
    public const string DeleteFloorSet = "Delete floor set";
    public const string DeleteEvent = "Delete event";
    public const string DeleteEventQuestion = "Delete this event? The visit and its players stay.";
    public const string EncounterNotFound = "Encounter not found.";
    public const string Encounters = "Encounters";
    public const string NoEncounters = "No encounters";
    public const string SearchEncounters = "Search encounters";
    public const string UnknownDuty = "Unknown";

    #endregion

    #region Methods

    public static string DeleteFloorSetQuestion(bool is_only_floor_set)
    {
        return is_only_floor_set
        ? "Delete this floor set? It's the only one in the run, so the run is deleted too."
        : "Delete this floor set? The run stays.";
    }

    public static string YourMarkers(int count)
    {
        return count == 1 ? "Your Marker" : "Your Markers";
    }

    public static string YourJobs(int count)
    {
        return count == 1 ? "Your Job" : "Your Jobs";
    }

    public static string Players(int count)
    {
        return $"Players ({count})";
    }

    public static string Hunters(int count)
    {
        return $"Hunters ({count})";
    }

    #endregion
}
