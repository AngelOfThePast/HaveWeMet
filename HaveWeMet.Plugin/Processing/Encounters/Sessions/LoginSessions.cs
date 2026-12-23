using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class LoginSessions
{
    #region Properties

    public static int Version { get; private set; }

    #endregion

    #region Get

    public static List<int> OverworldIds(LoginSession session)
    {
        return session.Entries.Where(e => e.IsOverworld)
                              .Select(e => e.Id)
                              .ToList();
    }

    public static List<LoginSession> Load()
    {
        var interactionNames = Interactions.NamesByEncounter();
        return PlayerEncounterService.GetEncounterListItems().Where(r => r.session_started != null)
                                                             .GroupBy(r => r.session_started!.Value)
                                                             .Select(r => ToSession(r, interactionNames))
                                                             .OfType<LoginSession>()
                                                             .OrderByDescending(s => s.Started)
                                                             .ToList();
    }

    private static LoginSession? ToSession(IGrouping<long, EncounterListItemDTO> saved_encounters, Dictionary<int, string> interaction_names)
    {
        var entries = saved_encounters.Select(r => ToEntry(r, interaction_names))
                                      .OfType<SessionEntry>()
                                      .OrderBy(e => e.Created)
                                      .ToList();
        if (!entries.Any(e => e.IsOverworld))
        {
            return null;
        }

        var contentId = saved_encounters.Select(r => r.your_content_id)
                                        .FirstOrDefault(i => i != null);
        return new LoginSession(saved_encounters.Key, entries.Max(e => e.Ended), (ulong?)contentId, entries);
    }

    private static SessionEntry? ToEntry(EncounterListItemDTO saved_encounter, Dictionary<int, string> interaction_names)
    {
        var territoryId = (uint)saved_encounter.territory_type_id;
        var ended = saved_encounter.ended == 0 ? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() : saved_encounter.ended;
        var entry = new SessionEntry(saved_encounter.id, saved_encounter.created, ended, territoryId, string.Empty, false, false);
        if (saved_encounter.hunt_train != 0)
        {
            return entry with { Name = saved_encounter.hunt_label ?? HuntNames.Train, IsHuntTrain = true };
        }

        if (saved_encounter.fate_farm != 0)
        {
            return entry with { Name = FateLabel.AllName, Place = FateFarms.ZoneNames(saved_encounter.id), IsFateFarm = true };
        }

        var zoneName = ZoneVisitNames.Name(territoryId, saved_encounter.ward);
        if (saved_encounter.interaction != 0)
        {
            return entry with { Name = interaction_names.GetValueOrDefault(saved_encounter.id, string.Empty), Place = zoneName, WorldId = (uint?)saved_encounter.world_id, IsInteraction = true };
        }

        if (saved_encounter.zone_visit != 0)
        {
            return entry with { Name = zoneName, WorldId = (uint?)saved_encounter.world_id, IsZoneVisit = true };
        }

        var encounterTerritory = Sheets.TerritoryLookup.GetValueOrDefault(territoryId);
        if (encounterTerritory?.LocationType.IsDuty() != true)
        {
            return null;
        }

        var dutyName = DeepDungeonSets.RunName(territoryId) ?? encounterTerritory.GetName();
        return entry with { Name = string.IsNullOrEmpty(dutyName) ? Language.Unknown : dutyName };
    }

    #endregion

    #region Update

    public static void Changed() => Version++;

    #endregion

    #region Delete

    public static bool Delete(IReadOnlyCollection<int> encounter_ids)
    {
        var inProgressId = ServiceContext.EncounterService.CurrentEncounter?.Id;
        var ids = encounter_ids.Where(i => i != inProgressId)
                               .ToList();
        if (ids.Count == 0 || !PlayerEncounterService.DeleteEncountersForEveryone(ids))
        {
            return false;
        }

        Version++;
        return true;
    }

    #endregion
}

public sealed record SessionEntry(int Id, long Created, long Ended, uint TerritoryId, string Name, bool IsZoneVisit, bool IsHuntTrain, uint? WorldId = null, bool IsInteraction = false, string Place = "", bool IsFateFarm = false)
{
    #region Properties

    public bool IsOverworld => this.IsZoneVisit || this.IsHuntTrain || this.IsFateFarm || this.IsInteraction;

    #endregion

    #region Answers

    public bool Mentions(string search)
    {
        return this.Name.Contains(search, StringComparison.OrdinalIgnoreCase) || this.Place.Contains(search, StringComparison.OrdinalIgnoreCase);
    }

    #endregion
}

public sealed record LoginSession(long Started, long Ended, ulong? YourContentId, IReadOnlyList<SessionEntry> Entries)
{
    #region Answers

    public bool Mentions(string search)
    {
        return this.Entries.Any(e => e.Mentions(search));
    }

    #endregion
}
