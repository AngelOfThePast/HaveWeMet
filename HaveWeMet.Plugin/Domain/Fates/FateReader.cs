using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game.Fate;
using FFXIVClientStructs.FFXIV.Client.Game.Object;
using FFXIVClientStructs.FFXIV.Client.Game.UI;
using HaveWeMet.Data;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public readonly record struct NearbyFate(uint FateId, Vector3 Center, float Radius, bool AreYouFighting)
{
    #region Methods

    public bool Contains(Vector3 position) =>
        Vector2.Distance(new Vector2(position.X, position.Z), new Vector2(Center.X, Center.Z)) <= Radius;

    #endregion
}

public readonly record struct FateStatus(FateState State, byte Progress)
{
    #region Properties

    public bool IsOngoing => State is FateState.Preparing or FateState.Running or FateState.Ending;

    public bool HasFailed => State == FateState.Failed;

    public bool HasEnded => State == FateState.Ended;

    #endregion
}

public sealed record FateFrame(uint TerritoryId, uint WorldId, uint YourJobId, NearbyFate? Current, Dictionary<uint, FateStatus> Statuses);

public static unsafe class FateReader
{
    #region Methods

    public static FateFrame? Read(uint yourJobId)
    {
        var territoryId = (uint)Plugin.ClientStateHandler.TerritoryType;
        if (ServiceContext.ConfigService.GetConfig().FateEncounters == ActivityEncounters.None || !IsOverworld(territoryId))
        {
            return null;
        }

        var manager = FateManager.Instance();
        return manager == null ? null : new FateFrame(territoryId, Plugin.PlayerState.CurrentWorld.RowId, yourJobId, ReadCurrent(manager), ReadStatuses(manager));
    }

    private static bool IsOverworld(uint territoryId) =>
        Sheets.Locations.TryGetValue(territoryId, out var location) && location.LocationType == LocationType.Overworld;

    private static NearbyFate? ReadCurrent(FateManager* manager)
    {
        var fate = manager->CurrentFate;
        return fate == null || !StatusOf(fate).IsOngoing ? null : new NearbyFate(fate->FateId, fate->Location, fate->Radius, AreYouFighting(fate->FateId));
    }

    private static Dictionary<uint, FateStatus> ReadStatuses(FateManager* manager)
    {
        var statuses = new Dictionary<uint, FateStatus>();
        foreach (var fate in manager->Fates)
        {
            if (fate.Value != null)
            {
                statuses[fate.Value->FateId] = StatusOf(fate.Value);
            }
        }
        return statuses;
    }

    private static FateStatus StatusOf(FateContext* fate) =>
        new(fate->State, fate->Progress);

    private static bool AreYouFighting(uint fateId)
    {
        var hater = &UIState.Instance()->Hater;
        var enemyIds = new HashSet<uint>();
        for (var i = 0; i < Math.Min(hater->HaterCount, hater->Haters.Length); i++)
        {
            enemyIds.Add(hater->Haters[i].EntityId);
        }

        return enemyIds.Count > 0 && Plugin.ObjectCollection.OfType<IBattleNpc>().Any(enemy => enemyIds.Contains(enemy.EntityId) && FateIdOf(enemy) == fateId);
    }

    private static uint FateIdOf(IGameObject gameObject) => ((GameObject*)gameObject.Address)->FateId;

    #endregion
}
