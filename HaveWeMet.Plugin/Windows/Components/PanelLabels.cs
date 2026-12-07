namespace HaveWeMet.Windows.Components;

public static class PanelLabels
{
    public const string BackToDuties = "Back to duties";
    public const string BackToDutiesTooltip = "Return to this player's duty list.";
    public const string BackToPlayer = "Back to player";
    public const string BackToPlayerTooltip = "Return to the player you opened this encounter from.";
    public const string ReturnToEncounter = "Return to encounter";
    public const string ReturnToEncounterTooltip = "Go back to the encounter you opened this player from.";
    public const string Seen = "Seen";
    public const string Clears = "Clears";
    public const string TotalSeen = "Total Seen";
    public const string TotalClears = "Total Clears";
    public const string Date = "Date";
    public const string TimeAgo = "Ago";
    public const string Class = "Class";
    public const string Result = "Result";
    public const string Wipes = "Wipes";
    public const string Deaths = "Deaths";
    public const string YourDeaths = "Your Deaths";
    public const string Character = "Character";
    public const string Cleared = "Clear";
    public const string NotCleared = "Not cleared";
    public const string MarkAsCleared = "Mark as cleared";
    public const string MarkAsNotCleared = "Mark as not cleared";
    public const string DeleteForThisPlayer = "Delete (this player only)";
    public const string DeleteForEveryone = "Delete for everyone in this encounter";
    public const string DeleteEncounter = "Delete encounter";
    public const string EncounterNotFound = "Encounter not found.";
    public const string Encounters = "Encounters";
    public const string NoEncounters = "No encounters";
    public const string SearchEncounters = "Search encounters";
    public const string UnknownDuty = "Unknown";
    public static string YourJobs(int count) => count == 1 ? "Your Job" : "Your Jobs";

    public static string Players(int count) => $"Players ({count})";
}
