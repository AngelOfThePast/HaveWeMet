using System;
using System.Collections.Generic;
using System.Numerics;
using Dalamud.Game.ClientState.Conditions;
using Dalamud.Game.ClientState.Objects.Enums;
using Dalamud.Game.ClientState.Objects.Types;
using GameObject = FFXIVClientStructs.FFXIV.Client.Game.Object.GameObject;

namespace HaveWeMet;

public static class FateInteractionWatcher
{
    #region Fields

    private const float InteractionReach = 7f;

    #endregion

    #region Properties

    private static HashSet<ConditionFlag> InteractionFlags { get; } = [ConditionFlag.Occupied, ConditionFlag.Occupied30, ConditionFlag.Occupied33, ConditionFlag.Occupied38, ConditionFlag.Occupied39, ConditionFlag.OccupiedInEvent, ConditionFlag.OccupiedInQuestEvent];

    public static FateInteraction? Last { get; private set; }

    #endregion

    #region Start and Stop

    public static void Start() => Plugin.ConditionHandler.ConditionChange += OnConditionChange;

    public static void Dispose() => Plugin.ConditionHandler.ConditionChange -= OnConditionChange;

    #endregion

    #region Game Events

    private static void OnConditionChange(ConditionFlag flag, bool is_on)
    {
        if (is_on && IsInteracting(flag))
        {
            SafeAction.Run(NoteInteraction, "Failed to note an interaction at a FATE.");
        }
    }

    private static bool IsInteracting(ConditionFlag flag)
    {
        return InteractionFlags.Contains(flag) || (flag == ConditionFlag.Casting && IsCastingOnTarget());
    }

    private static bool IsCastingOnTarget()
    {
        var you = Plugin.ObjectTable.LocalPlayer;
        return you?.IsCasting == true && you.CastTargetObjectId == Plugin.TargetManager.Target?.GameObjectId;
    }

    private static void NoteInteraction()
    {
        var target = Plugin.TargetManager.Target;
        if (target != null && CanJoinWith(target) && IsInReach(target))
        {
            Last = new FateInteraction(FateIdOf(target), target.Position, DateTimeOffset.UtcNow.ToUnixTimeMilliseconds());
        }
    }

    private static bool CanJoinWith(IGameObject target)
    {
        return target.ObjectKind == ObjectKind.EventObj || (target.ObjectKind == ObjectKind.EventNpc && FateIdOf(target) != 0);
    }

    private static unsafe uint FateIdOf(IGameObject target) => ((GameObject*)target.Address)->FateId;

    private static bool IsInReach(IGameObject target)
    {
        var you = Plugin.ObjectTable.LocalPlayer;
        return you != null && Vector3.Distance(you.Position, target.Position) <= InteractionReach + target.HitboxRadius;
    }

    #endregion
}

public readonly record struct FateInteraction(uint FateId, Vector3 Position, long At);
