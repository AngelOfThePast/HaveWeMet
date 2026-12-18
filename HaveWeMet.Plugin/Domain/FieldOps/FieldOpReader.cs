using System.Linq;
using System.Numerics;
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
    private static readonly uint[] BozjaJoinedStatusIds = [DutiesAsAssignedStatusId];
    private static readonly uint[] InsideRaidStatusIds = [HoofingItStatusId];
    private static readonly uint[] BaldesionArsenalStatusIds = [HoofingItStatusId, EurekaResurrectionRestrictedStatusId];
    private static uint LastTerritoryId;
    private static bool IsFieldOpTerritory;
    private static bool IsBozjaTerritory;

    #endregion

    #region Methods

    public static FieldOpFrame? Read(Vector3 your_position, uint[] your_status_ids)
    {
        if (!IsInFieldOp())
        {
            return null;
        }

        return new FieldOpFrame(ReadCriticalEngagement(your_position) ?? ReadBaldesionArsenal(your_position, your_status_ids) ?? ReadNotoriousMonster(), PartyRoster.ReadCurrentContentIds());
    }

    private static bool IsInFieldOp()
    {
        var territoryId = (uint)Plugin.ClientStateHandler.TerritoryType;
        if (territoryId == LastTerritoryId)
        {
            return IsFieldOpTerritory;
        }

        LastTerritoryId = territoryId;
        IsFieldOpTerritory = DutyCategories.Of(territoryId) == DutyCategory.FieldOperation;
        IsBozjaTerritory = DefaultTagCatalog.ContentFinderCondition(territoryId)?.ContentType.RowId == BozjaContentType;
        return IsFieldOpTerritory;
    }

    private static FieldOpEvent? ReadCriticalEngagement(Vector3 your_position)
    {
        var container = DynamicEventContainer.GetInstance();
        if (container == null)
        {
            return null;
        }

        var engagement = container->GetCurrentEvent();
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
        if (LastTerritoryId != HydatosTerritoryId ||
            !your_status_ids.Any(BaldesionArsenalStatusIds.Contains))
        {
            return null;
        }

        return new FieldOpEvent(EncounterEventType.FieldOpRaid, FieldOpRaids.BaldesionArsenalId, your_position, float.MaxValue, BaldesionArsenalStatusIds);
    }

    private static FieldOpEvent? ReadNotoriousMonster()
    {
        var manager = FateManager.Instance();
        if (manager == null ||
            manager->CurrentFate == null ||
            manager->CurrentFate->EurekaFate != EurekaNotoriousMonsterKind)
        {
            return null;
        }

        var fate = manager->CurrentFate;
        return new FieldOpEvent(EncounterEventType.NotoriousMonster, fate->FateId, fate->Location, fate->Radius);
    }

    #endregion
}
