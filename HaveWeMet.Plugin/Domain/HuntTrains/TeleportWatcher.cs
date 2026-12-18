using System;
using System.Numerics;
using Dalamud.Game.ClientState.Conditions;

namespace HaveWeMet;

public sealed record TeleportLanding(uint TerritoryId, Vector3 Position, bool ByGate, Vector3? Entrance = null);

public static class TeleportWatcher
{
    #region Fields

    private const uint TeleportActionId = 5;
    private const uint ReturnActionId = 6;
    private const long CastToLoadingMilliseconds = 4000;
    private static long LastCastAt;
    private static bool IsTeleporting;
    private static uint LastTerritoryId;
    private static bool WasLoading;
    private static Vector3? LastPosition;

    #endregion

    #region Methods

    public static TeleportLanding? Read()
    {
        if (Plugin.ConditionHandler.Any(ConditionFlag.BetweenAreas, ConditionFlag.BetweenAreas51))
        {
            WasLoading = true;
            if (Environment.TickCount64 - LastCastAt <= CastToLoadingMilliseconds)
            {
                IsTeleporting = true;
            }

            return null;
        }

        if (Plugin.ObjectCollection.LocalPlayer is not { } you)
        {
            return null;
        }

        if (you.IsCasting &&
            you.CastActionId is TeleportActionId or ReturnActionId)
        {
            LastCastAt = Environment.TickCount64;
        }

        var territoryId = (uint)Plugin.ClientStateHandler.TerritoryType;
        var hasChangedZones = LastTerritoryId != 0 &&
                              LastTerritoryId != territoryId;
        LastTerritoryId = territoryId;
        var hasMoved = hasChangedZones ||
                       WasLoading;
        WasLoading = false;
        var entrance = LastPosition;
        LastPosition = you.Position;
        if (!IsTeleporting)
        {
            return hasMoved &&
                   Aetherytes.IsAtGate(territoryId, you.Position.X, you.Position.Z) ? new TeleportLanding(territoryId, you.Position, true, entrance) : null;
        }

        IsTeleporting = false;
        LastCastAt = 0;
        return new TeleportLanding(territoryId, you.Position, false);
    }

    #endregion
}
