namespace HaveWeMet;

public static class CurrentPlace
{
    #region Properties

    public static uint TerritoryId => Plugin.ClientStateHandler.TerritoryType;

    public static uint MapId => Plugin.ClientStateHandler.MapId;

    #endregion
}
