using FFXIVClientStructs.FFXIV.Client.Game;

namespace HaveWeMet;

public static unsafe class CurrentPlace
{
    #region Properties

    public static uint TerritoryId => Plugin.ClientStateHandler.TerritoryType;

    public static uint MapId => Plugin.ClientStateHandler.MapId;

    public static uint DutyId => GameMain.Instance()->CurrentContentFinderConditionId;

    #endregion
}
