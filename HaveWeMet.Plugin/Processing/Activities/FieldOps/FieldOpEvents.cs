using System.Collections.Generic;
using System.Linq;
using Lumina.Excel.Sheets;

namespace HaveWeMet;

public static class FieldOpEvents
{
    #region Properties

    public static EncounterEventType[] RaidTypes { get; } = [EncounterEventType.FieldOpRaid];

    public static EncounterEventType[] VisitEventTypes { get; } = [EncounterEventType.Fate, EncounterEventType.NotoriousMonster, EncounterEventType.CriticalEngagement];

    #endregion

    #region Get

    public static IEnumerable<(List<uint> JobIds, long Started)> EachRaid<TOwner>(IEnumerable<EventJobs<TOwner>> raids)
    {
        return raids.Select(r => (r.JobIds, r.Started));
    }

    public static IEnumerable<(List<uint> JobIds, long Started)> EachVisit<TOwner>(IEnumerable<EventJobs<TOwner>> events)
    {
        return events.GroupBy(v => v.EncounterId)
                     .Select(v => (JobsIn(v), v.Max(e => e.Started)));
    }

    private static List<uint> JobsIn<TOwner>(IEnumerable<EventJobs<TOwner>> events)
    {
        return events.SelectMany(e => e.JobIds)
                     .Select(JobRoleLookup.ResolveJob)
                     .Distinct()
                     .ToList();
    }

    public static List<EncounterEvent> ForEncounter(int encounter_id) => RepositoryContext.EncounterEventRepository.GetEvents(encounter_id);

    public static List<EncounterEventPlayer> Players(int event_id) => RepositoryContext.EncounterEventRepository.GetPlayers(event_id);

    public static void Delete(int event_id) => RepositoryContext.EncounterEventRepository.DeleteEvent(event_id);

    public static void SetCleared(int event_id, bool is_cleared) => RepositoryContext.EncounterEventRepository.SetCleared(event_id, is_cleared);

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

        var eventName = encounter_event.Type switch
        {
            EncounterEventType.NotoriousMonster => NotoriousMonsters.Name(encounter_event.GameId),
            EncounterEventType.Fate => NotoriousMonsters.FateName(encounter_event.GameId),
            _ => Plugin.DataManager.GetExcelSheet<DynamicEvent>().GetRowOrDefault(encounter_event.GameId)?.Name.ExtractText(),
        };

        return string.IsNullOrEmpty(eventName) ? string.Format(Language.EventWithoutName, TypeName(encounter_event.Type), encounter_event.GameId) : eventName;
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
        return RepositoryContext.EncounterEventRepository.GetEventKeys().Select(k => TagFor(k.Type, k.GameId))
                                                                        .OfType<Tag>();
    }

    private static Tag? TagFor(EncounterEventType type, uint game_id)
    {
        var tagType = TagTypeOf(type);
        return tagType == null ? null : DefaultTagCatalog.Create(tagType.Value, game_id);
    }

    public static void EnsureTag(EncounterEventType type, uint game_id)
    {
        var tagType = TagTypeOf(type);
        if (tagType != null)
        {
            ServiceContext.TagService.GetOrCreateDefaultTag(tagType.Value, game_id);
        }
    }

    public static string TypeName(EncounterEventType type)
    {
        return type switch
        {
            EncounterEventType.Fate => Language.FateEvent,
            EncounterEventType.NotoriousMonster => Language.NotoriousMonsterEvent,
            EncounterEventType.CriticalEngagement => Language.CriticalEngagementEvent,
            EncounterEventType.DeepDungeonSet => Language.FloorSetEvent,
            _ => Language.RaidEvent,
        };
    }

    #endregion
}
