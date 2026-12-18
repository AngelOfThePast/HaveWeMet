using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;
using HaveWeMet.Windows.Components;
using Lumina.Excel.Sheets;

namespace HaveWeMet.Domain;

public static class FieldOpEvents
{
    #region Fields

    public static readonly EncounterEventType[] RaidTypes = [EncounterEventType.FieldOpRaid];
    public static readonly EncounterEventType[] VisitEventTypes = [EncounterEventType.Fate, EncounterEventType.NotoriousMonster, EncounterEventType.CriticalEngagement];

    #endregion

    #region Methods

    public static IEnumerable<(List<uint> JobIds, long Started)> EachRaid<TOwner>(IEnumerable<EventJobs<TOwner>> raids) =>
        raids.Select(raid => (raid.JobIds, raid.Started));

    public static IEnumerable<(List<uint> JobIds, long Started)> EachVisit<TOwner>(IEnumerable<EventJobs<TOwner>> events) => events
        .GroupBy(visitEvent => visitEvent.EncounterId)
        .Select(visit => (visit.SelectMany(visitEvent => visitEvent.JobIds).Select(JobRoleData.ResolveJob).Distinct().ToList(), visit.Max(visitEvent => visitEvent.Started)));

    public static List<EncounterEvent> ForEncounter(int encounterId) =>
        RepositoryContext.EncounterEventRepository.GetEvents(encounterId);

    public static List<EncounterEventPlayer> Players(int eventId) =>
        RepositoryContext.EncounterEventRepository.GetPlayers(eventId);

    public static void Delete(int eventId) =>
        RepositoryContext.EncounterEventRepository.DeleteEvent(eventId);

    public static void SetCleared(int eventId, bool cleared) =>
        RepositoryContext.EncounterEventRepository.SetCleared(eventId, cleared);

    public static string Name(EncounterEvent encounterEvent)
    {
        if (encounterEvent.Type == EncounterEventType.DeepDungeonSet)
        {
            return DeepDungeonSets.Of(encounterEvent.GameId)?.FloorRange ?? TypeName(encounterEvent.Type);
        }

        if (encounterEvent.Type == EncounterEventType.FieldOpRaid)
        {
            return FieldOpRaids.Name(encounterEvent.GameId);
        }

        var name = encounterEvent.Type switch
        {
            EncounterEventType.NotoriousMonster => NotoriousMonsters.Name(encounterEvent.GameId),
            EncounterEventType.Fate => NotoriousMonsters.FateName(encounterEvent.GameId),
            _ => Plugin.DataManager.GetExcelSheet<DynamicEvent>().GetRowOrDefault(encounterEvent.GameId)?.Name.ExtractText(),
        };

        return string.IsNullOrEmpty(name) ? $"{TypeName(encounterEvent.Type)} {encounterEvent.GameId}" : name;
    }

    public static TagType? TagTypeOf(EncounterEventType type) => type switch
    {
        EncounterEventType.CriticalEngagement or EncounterEventType.FieldOpRaid => TagType.CriticalEngagement,
        EncounterEventType.NotoriousMonster => TagType.NotoriousMonster,
        EncounterEventType.DeepDungeonSet => TagType.Duty,
        _ => null,
    };

    public static IEnumerable<Tag> TagsForRecordedEvents() =>
        RepositoryContext.EncounterEventRepository.GetEventKeys()
            .Select(key => TagTypeOf(key.Type) is { } tagType ? DefaultTagCatalog.Create(tagType, key.GameId) : null)
            .OfType<Tag>();

    public static void EnsureTag(EncounterEventType type, uint gameId)
    {
        if (TagTypeOf(type) is { } tagType)
        {
            ServiceContext.TagService.GetOrCreateDefaultTag(tagType, gameId);
        }
    }

    public static string TypeName(EncounterEventType type) => type switch
    {
        EncounterEventType.Fate => "FATE",
        EncounterEventType.NotoriousMonster => "Notorious Monster",
        EncounterEventType.CriticalEngagement => "Critical Engagement",
        EncounterEventType.DeepDungeonSet => "Floor Set",
        _ => "Raid",
    };

    #endregion
}
