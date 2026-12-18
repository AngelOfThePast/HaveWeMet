using System.Collections.Generic;
using System.Linq;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static class FieldOpEvents
{
    #region Fields

    public static readonly EncounterEventType[] RaidTypes = [EncounterEventType.FieldOpRaid];
    public static readonly EncounterEventType[] VisitEventTypes = [EncounterEventType.Fate, EncounterEventType.NotoriousMonster, EncounterEventType.CriticalEngagement];

    #endregion

    #region Methods

    public static IEnumerable<(List<uint> JobIds, long Started)> EachRaid<TOwner>(IEnumerable<EventJobs<TOwner>> raids)
    {
        return raids.Select(r => (r.JobIds, r.Started));
    }

    public static IEnumerable<(List<uint> JobIds, long Started)> EachVisit<TOwner>(IEnumerable<EventJobs<TOwner>> events)
    {
        return events
        .GroupBy(v => v.EncounterId)
        .Select(v => (v.SelectMany(visitEvent => visitEvent.JobIds)
                       .Select(JobRoleData.ResolveJob)
                       .Distinct()
                       .ToList(), v.Max(visitEvent => visitEvent.Started)));
    }

    public static List<EncounterEvent> ForEncounter(int encounter_id)
    {
        return RepositoryContext.EncounterEventRepository.GetEvents(encounter_id);
    }

    public static List<EncounterEventPlayer> Players(int event_id)
    {
        return RepositoryContext.EncounterEventRepository.GetPlayers(event_id);
    }

    public static void Delete(int event_id)
    {
        RepositoryContext.EncounterEventRepository.DeleteEvent(event_id);
    }

    public static void SetCleared(int event_id, bool cleared)
    {
        RepositoryContext.EncounterEventRepository.SetCleared(event_id, cleared);
    }

    public static string Name(EncounterEvent encounter_event)
    {
        if (encounter_event.Type == EncounterEventType.DeepDungeonSet)
        {
            return DeepDungeonSets.Of(encounter_event.GameId)?.FloorRange ?? TypeName(encounter_event.Type);
        }

        if (encounter_event.Type == EncounterEventType.FieldOpRaid)
        {
            return FieldOpRaids.Name(encounter_event.GameId);
        }

        var name = encounter_event.Type switch
        {
            EncounterEventType.NotoriousMonster => NotoriousMonsters.Name(encounter_event.GameId),
            EncounterEventType.Fate => NotoriousMonsters.FateName(encounter_event.GameId),
            _ => Plugin.DataManager.GetExcelSheet<DynamicEvent>().GetRowOrDefault(encounter_event.GameId)?.Name.ExtractText(),
        };

        return string.IsNullOrEmpty(name) ? $"{TypeName(encounter_event.Type)} {encounter_event.GameId}" : name;
    }

    public static TagType? TagTypeOf(EncounterEventType type)
    {
        return type switch
        {
            EncounterEventType.CriticalEngagement or EncounterEventType.FieldOpRaid => TagType.CriticalEngagement,
            EncounterEventType.NotoriousMonster => TagType.NotoriousMonster,
            EncounterEventType.DeepDungeonSet => TagType.Duty,
            _ => null,
        };
    }

    public static IEnumerable<Tag> TagsForRecordedEvents()
    {
        return RepositoryContext.EncounterEventRepository.GetEventKeys()
            .Select(k => TagTypeOf(k.Type) is { } tagType ? DefaultTagCatalog.Create(tagType, k.GameId) : null)
            .OfType<Tag>();
    }

    public static void EnsureTag(EncounterEventType type, uint game_id)
    {
        if (TagTypeOf(type) is { } tagType)
        {
            ServiceContext.TagService.GetOrCreateDefaultTag(tagType, game_id);
        }
    }

    public static string TypeName(EncounterEventType type)
    {
        return type switch
        {
            EncounterEventType.Fate => "FATE",
            EncounterEventType.NotoriousMonster => "Notorious Monster",
            EncounterEventType.CriticalEngagement => "Critical Engagement",
            EncounterEventType.DeepDungeonSet => "Floor Set",
            _ => "Raid",
        };
    }

    #endregion
}
