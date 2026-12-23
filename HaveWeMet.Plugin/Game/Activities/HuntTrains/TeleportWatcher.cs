using System;
using System.Numerics;
using Dalamud.Game.ClientState.Conditions;

namespace HaveWeMet;

public static class TeleportWatcher
{
    #region Fields

    private const uint TeleportActionId = 5;
    private const uint ReturnActionId = 6;
    private const long CastToLoadingMilliseconds = 4000;

    #endregion

    #region Properties

    private static long LastCastAt { get; set; }
    private static bool IsTeleporting { get; set; }
    private static uint LastTerritoryId { get; set; }
    private static bool WasLoading { get; set; }
    private static Vector3? LastPosition { get; set; }

    #endregion

    #region Get

    public static TeleportLanding? Read()
    {
        if (Plugin.ConditionHandler.Any(ConditionFlag.BetweenAreas, ConditionFlag.BetweenAreas51))
        {
            WasLoading = true;
            IsTeleporting |= Environment.TickCount64 - LastCastAt <= CastToLoadingMilliseconds;
            return null;
        }

        var you = Plugin.ObjectTable.LocalPlayer;
        if (you == null)
        {
            return null;
        }

        var isCastingTravel = you.CastActionId == TeleportActionId || you.CastActionId == ReturnActionId;
        LastCastAt = you.IsCasting && isCastingTravel ? Environment.TickCount64 : LastCastAt;
        return ReadLanding(you.Position);
    }

    private static TeleportLanding? ReadLanding(Vector3 your_position)
    {
        var territoryId = (uint)Plugin.ClientStateHandler.TerritoryType;
        var hasChangedZones = LastTerritoryId != 0 && LastTerritoryId != territoryId;
        var hasMoved = hasChangedZones || WasLoading;
        var hasTeleported = IsTeleporting;
        var entrance = LastPosition;
        LastTerritoryId = territoryId;
        LastPosition = your_position;
        WasLoading = false;
        IsTeleporting = false;
        if (hasTeleported)
        {
            LastCastAt = 0;
            return new TeleportLanding(territoryId, your_position, false);
        }

        var hasUsedGate = hasMoved && Aetherytes.IsAtGate(territoryId, your_position.X, your_position.Z);
        return hasUsedGate ? new TeleportLanding(territoryId, your_position, true, entrance) : null;
    }

    #endregion
}

public sealed record TeleportLanding(uint TerritoryId, Vector3 Position, bool ByGate, Vector3? Entrance = null);
