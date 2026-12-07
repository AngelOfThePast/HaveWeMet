using System.Numerics;
using FFXIVClientStructs.FFXIV.Client.Game.Fate;
using FFXIVClientStructs.FFXIV.Client.Game.InstanceContent;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public static unsafe class FieldOpReader
{
    private const byte EurekaNotoriousMonsterKind = 1;
    private const byte RaidEventType = 4;
    private const float CriticalEngagementRadius = 50f;
    private const uint BozjaContentType = 29;
    private const uint DutiesAsAssignedStatusId = 2415;

    private static uint LastTerritoryId;
    private static bool IsFieldOpTerritory;
    private static bool IsBozjaTerritory;

    public static FieldOpFrame? Read(Vector3 yourPosition)
    {
        if (!IsInFieldOp())
            return null;

        return new FieldOpFrame(ReadCriticalEngagement(yourPosition) ?? ReadNotoriousMonster(), PartyRoster.ReadCurrentContentIds());
    }

    private static bool IsInFieldOp()
    {
        var territoryId = (uint)Plugin.ClientStateHandler.TerritoryType;
        if (territoryId == LastTerritoryId)
            return IsFieldOpTerritory;

        LastTerritoryId = territoryId;
        IsFieldOpTerritory = DutyCategories.Of(territoryId) == DutyCategory.FieldOperation;
        IsBozjaTerritory = DefaultTagCatalog.ContentFinderCondition(territoryId)?.ContentType.RowId == BozjaContentType;
        return IsFieldOpTerritory;
    }

    private static FieldOpEvent? ReadCriticalEngagement(Vector3 yourPosition)
    {
        var container = DynamicEventContainer.GetInstance();
        if (container == null)
            return null;

        var engagement = container->GetCurrentEvent();
        if (engagement == null)
            return null;

        return engagement->EventType == RaidEventType
            ? new FieldOpEvent(EncounterEventType.FieldOpRaid, engagement->DynamicEventId, yourPosition, float.MaxValue, JoinedStatusId())
            : new FieldOpEvent(EncounterEventType.CriticalEngagement, engagement->DynamicEventId, yourPosition, CriticalEngagementRadius, JoinedStatusId());
    }

    private static uint? JoinedStatusId() => IsBozjaTerritory ? DutiesAsAssignedStatusId : null;

    private static FieldOpEvent? ReadNotoriousMonster()
    {
        var manager = FateManager.Instance();
        if (manager == null || manager->CurrentFate == null || manager->CurrentFate->EurekaFate != EurekaNotoriousMonsterKind)
            return null;

        var fate = manager->CurrentFate;
        return new FieldOpEvent(EncounterEventType.NotoriousMonster, fate->FateId, fate->Location, fate->Radius);
    }
}
