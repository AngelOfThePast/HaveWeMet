namespace HaveWeMet;

public static class LocalPlayerReader
{
    #region Properties

    public static bool IsLoggedIn => Plugin.ClientStateHandler.IsLoggedIn;

    public static ulong ContentId => Plugin.PlayerState.ContentId;

    public static uint HomeWorldId => Plugin.PlayerState.HomeWorld.RowId;

    public static byte Level => Plugin.ObjectTable.LocalPlayer?.Level ?? 0;

    #endregion

    #region Get

    public static LocalPlayerData? Read()
    {
        if (!Plugin.PlayerState.IsLoaded || Plugin.ObjectTable.LocalPlayer == null)
        {
            return null;
        }

        var localPlayer = new LocalPlayerData
        {
            Name = Plugin.PlayerState.CharacterName,
            HomeWorld = HomeWorldId,
            ContentId = Plugin.PlayerState.ContentId,
            Customize = Plugin.ObjectTable.LocalPlayer.Customize.ToArray(),
        };

        return localPlayer.IsValid() ? localPlayer : null;
    }

    #endregion
}
