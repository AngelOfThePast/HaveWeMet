namespace HaveWeMet;

public class PlayerSettingsDeletionOptions
{
    #region Properties

    public bool KeepSettingsForPlayersWithNotes { get; set; } = true;

    public bool KeepSettingsForPlayersWithCategories { get; set; } = true;

    public bool KeepSettingsForPlayersWithEncounters { get; set; } = true;

    public bool KeepSettingsForPlayersSeenInLast90Days { get; set; } = true;

    #endregion
}
