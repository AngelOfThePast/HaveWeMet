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

    private static uint LastTerritoryId;
    private static bool IsFieldOpTerritory;

    public static FieldOpFrame? Read(Vector3 yourPosition)
    {
        if (!IsInFieldOp())
            return null;

        return new FieldOpFrame(ReadCriticalEngagement(yourPosition) ?? ReadFate(), PartyRoster.ReadCurrentContentIds());
    }

    private static bool IsInFieldOp()
    {
        var territoryId = (uint)Plugin.ClientStateHandler.TerritoryType;
        if (territoryId == LastTerritoryId)
            return IsFieldOpTerritory;

        LastTerritoryId = territoryId;
        IsFieldOpTerritory = DutyCategories.Of(territoryId) == DutyCategory.FieldOperation;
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
            ? new FieldOpEvent(EncounterEventType.FieldOpRaid, engagement->DynamicEventId, yourPosition, float.MaxValue)
            : new FieldOpEvent(EncounterEventType.CriticalEngagement, engagement->DynamicEventId, yourPosition, CriticalEngagementRadius);
    }

    private static FieldOpEvent? ReadFate()
    {
        var manager = FateManager.Instance();
        if (manager == null || manager->CurrentFate == null)
            return null;

        var fate = manager->CurrentFate;
        var type = fate->EurekaFate == EurekaNotoriousMonsterKind ? EncounterEventType.NotoriousMonster : EncounterEventType.Fate;
        return new FieldOpEvent(type, fate->FateId, fate->Location, fate->Radius);
    }
}
