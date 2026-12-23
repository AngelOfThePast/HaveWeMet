using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Game.ClientState.Objects.Types;
using FFXIVClientStructs.FFXIV.Client.Game.Fate;
using FFXIVClientStructs.FFXIV.Client.Game.InstanceContent;

namespace HaveWeMet;

public static unsafe class FieldOpReader
{
    #region Fields

    private const byte EurekaNotoriousMonsterKind = 1;
    private const float CriticalEngagementRadius = 50f;
    private const uint BozjaContentType = 29;
    private const uint DutiesAsAssignedStatusId = 2415;
    private const uint HoofingItStatusId = 1778;
    private const uint EurekaResurrectionRestrictedStatusId = 1755;
    private const uint HydatosTerritoryId = 827;

    #endregion

    #region Properties

    private static uint[] BozjaJoinedStatusIds { get; } = [DutiesAsAssignedStatusId];
    private static uint[] InsideRaidStatusIds { get; } = [HoofingItStatusId];
    private static uint[] BaldesionArsenalStatusIds { get; } = [HoofingItStatusId, EurekaResurrectionRestrictedStatusId];
    private static uint LastTerritoryId { get; set; }
    private static bool IsFieldOpTerritory { get; set; }
    private static bool IsBozjaTerritory { get; set; }

    #endregion

    #region Get

    public static List<IBattleNpc> ReadBattleNpcs()
    {
        return Plugin.ObjectTable.OfType<IBattleNpc>()
                                 .ToList();
    }

    public static FieldOpFrame? Read(Vector3 your_position, uint[] your_status_ids)
    {
        if (!IsInFieldOp())
        {
            return null;
        }

        var openEvent = ReadCriticalEngagement(your_position) ?? ReadBaldesionArsenal(your_position, your_status_ids) ?? ReadNotoriousMonster();
        return new FieldOpFrame(openEvent, PartyRoster.ReadCurrentContentIds());
    }

    private static bool IsInFieldOp()
    {
        var territoryId = (uint)Plugin.ClientStateHandler.TerritoryType;
        if (territoryId != LastTerritoryId)
        {
            LastTerritoryId = territoryId;
            IsFieldOpTerritory = DutyCategories.Of(territoryId) == DutyCategory.FieldOperation;
            IsBozjaTerritory = DefaultTagCatalog.DutyFinderEntry(territoryId)?.ContentType.RowId == BozjaContentType;
        }

        return IsFieldOpTerritory;
    }

    private static FieldOpEvent? ReadCriticalEngagement(Vector3 your_position)
    {
        var container = DynamicEventContainer.GetInstance();
        var engagement = container == null ? null : container->GetCurrentEvent();
        if (engagement == null)
        {
            return null;
        }

        return engagement->EventType == FieldOpRaids.RaidEventType
            ? new FieldOpEvent(EncounterEventType.FieldOpRaid, engagement->DynamicEventId, your_position, float.MaxValue, IsBozjaTerritory ? BozjaJoinedStatusIds : InsideRaidStatusIds)
            : new FieldOpEvent(EncounterEventType.CriticalEngagement, engagement->DynamicEventId, your_position, CriticalEngagementRadius, IsBozjaTerritory ? BozjaJoinedStatusIds : null);
    }

    private static FieldOpEvent? ReadBaldesionArsenal(Vector3 your_position, uint[] your_status_ids)
    {
        if (LastTerritoryId != HydatosTerritoryId || !your_status_ids.Any(BaldesionArsenalStatusIds.Contains))
        {
            return null;
        }

        return new FieldOpEvent(EncounterEventType.FieldOpRaid, FieldOpRaids.BaldesionArsenalId, your_position, float.MaxValue, BaldesionArsenalStatusIds);
    }

    private static FieldOpEvent? ReadNotoriousMonster()
    {
        var manager = FateManager.Instance();
        if (manager == null || manager->CurrentFate == null || manager->CurrentFate->EurekaFate != EurekaNotoriousMonsterKind)
        {
            return null;
        }

        var fate = manager->CurrentFate;
        return new FieldOpEvent(EncounterEventType.NotoriousMonster, fate->FateId, fate->Location, fate->Radius);
    }

    #endregion
}
