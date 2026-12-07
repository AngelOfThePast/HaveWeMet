using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;
using Lumina.Excel.Sheets;

namespace HaveWeMet.Domain;

public static class FieldOpEvents
{
    public static List<EncounterEvent> ForEncounter(int encounterId) =>
        RepositoryContext.EncounterEventRepository.GetEvents(encounterId);

    public static List<EncounterEventPlayer> Players(int eventId) =>
        RepositoryContext.EncounterEventRepository.GetPlayers(eventId);

    public static string Name(EncounterEvent encounterEvent)
    {
        var name = encounterEvent.Type is EncounterEventType.Fate or EncounterEventType.NotoriousMonster
            ? Plugin.DataManager.GetExcelSheet<Fate>().GetRowOrDefault(encounterEvent.GameId)?.Name.ExtractText()
            : Plugin.DataManager.GetExcelSheet<DynamicEvent>().GetRowOrDefault(encounterEvent.GameId)?.Name.ExtractText();

        return string.IsNullOrEmpty(name) ? $"{TypeName(encounterEvent.Type)} {encounterEvent.GameId}" : name;
    }

    public static TagType? TagTypeOf(EncounterEventType type) => type switch
    {
        EncounterEventType.CriticalEngagement or EncounterEventType.FieldOpRaid => TagType.CriticalEngagement,
        EncounterEventType.NotoriousMonster => TagType.NotoriousMonster,
        _ => null,
    };

    public static IEnumerable<Tag> TagsForRecordedEvents() =>
        RepositoryContext.EncounterEventRepository.GetEventKeys()
            .Select(key => TagTypeOf(key.Type) is { } tagType ? DefaultTagCatalog.Create(tagType, key.GameId) : null)
            .OfType<Tag>();

    public static void EnsureTag(EncounterEventType type, uint gameId)
    {
        if (TagTypeOf(type) is { } tagType)
            ServiceContext.TagService.GetOrCreateDefaultTag(tagType, gameId);
    }

    public static string TypeName(EncounterEventType type) => type switch
    {
        EncounterEventType.Fate => "FATE",
        EncounterEventType.NotoriousMonster => "Notorious Monster",
        EncounterEventType.CriticalEngagement => "Critical Engagement",
        _ => "Raid",
    };
}
