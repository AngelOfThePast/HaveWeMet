using System.Collections.Generic;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;
using Lumina.Excel.Sheets;

namespace HaveWeMet.Domain;

public static class FieldOpEvents
{
    public static List<EncounterEvent> ForEncounter(int encounterId) =>
        RepositoryContext.EncounterEventRepository.GetEvents(encounterId);

    public static List<int> PlayerIds(int eventId) =>
        RepositoryContext.EncounterEventRepository.GetPlayerIds(eventId);

    public static string Name(EncounterEvent encounterEvent)
    {
        var name = encounterEvent.Type is EncounterEventType.Fate or EncounterEventType.NotoriousMonster
            ? Plugin.DataManager.GetExcelSheet<Fate>().GetRowOrDefault(encounterEvent.GameId)?.Name.ExtractText()
            : Plugin.DataManager.GetExcelSheet<DynamicEvent>().GetRowOrDefault(encounterEvent.GameId)?.Name.ExtractText();

        return string.IsNullOrEmpty(name) ? $"{TypeName(encounterEvent.Type)} {encounterEvent.GameId}" : name;
    }

    public static string TypeName(EncounterEventType type) => type switch
    {
        EncounterEventType.Fate => "FATE",
        EncounterEventType.NotoriousMonster => "Notorious Monster",
        EncounterEventType.CriticalEngagement => "Critical Engagement",
        _ => "Raid",
    };
}
