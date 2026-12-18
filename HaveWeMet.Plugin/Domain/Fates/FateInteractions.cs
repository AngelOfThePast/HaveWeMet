using System;
using System.Numerics;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;
using GameObject = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;

namespace HaveWeMet;

public readonly record struct FateInteraction(uint FateId, Vector3 Position, long At);

public static class FateInteractions
{
    #region Fields

    private const float InteractionReach = 7f;

    #endregion

    #region Properties

    public static FateInteraction? Last { get; private set; }

    #endregion

    #region Methods

    public static void Start()
    {
        Plugin.ConditionHandler.ConditionChange += OnConditionChange;
    }

    public static void Dispose()
    {
        Plugin.ConditionHandler.ConditionChange -= OnConditionChange;
    }

    private static void OnConditionChange(ConditionFlag flag, bool is_on)
    {
        if (is_on &&
            IsInteracting(flag))
        {
            SafeAction.Run(Note, "Failed to note an interaction at a FATE.");
        }
    }

    private static bool IsInteracting(ConditionFlag flag)
    {
        return flag switch
        {
            ConditionFlag.Occupied or ConditionFlag.Occupied30 or ConditionFlag.Occupied33 or ConditionFlag.Occupied38 or ConditionFlag.Occupied39 => true,
            ConditionFlag.OccupiedInEvent or ConditionFlag.OccupiedInQuestEvent => true,
            ConditionFlag.Casting => IsCastingOnTarget(),
            _ => false,
        };
    }

    private static bool IsCastingOnTarget()
    {
        return Plugin.ObjectCollection.LocalPlayer is { IsCasting: true } you &&
               you.CastTargetObjectId == Plugin.TargetManager.Target?.GameObjectId;
    }

    private static void Note()
    {
        if (Plugin.TargetManager.Target is not { } target ||
            !CanJoinWith(target) ||
            !IsInReach(target))
        {
            return;
        }

        Last = new FateInteraction(FateIdOf(target), target.Position, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
    }

    private static bool CanJoinWith(IGameObject target)
    {
        return target.ObjectKind == ObjectKind.EventObj ||
               (target.ObjectKind == ObjectKind.EventNpc &&
                FateIdOf(target) != 0);
    }

    private static bool IsInReach(IGameObject target)
    {
        return Plugin.ObjectCollection.LocalPlayer is { } you &&
               Vector3.Distance(you.Position, target.Position) <= InteractionReach + target.HitboxRadius;
    }

    private static unsafe uint FateIdOf(IGameObject target)
    {
        return ((GameObject*)target.Address)->FateId;
    }

    #endregion
}
