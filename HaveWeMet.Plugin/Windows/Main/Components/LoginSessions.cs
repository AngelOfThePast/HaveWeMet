using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public sealed record SessionEntry(int Id, long Created, long Ended, uint TerritoryId, string Name, bool IsZoneVisit, bool IsHuntTrain, uint? WorldId = null, bool IsInteraction = false, string Place = "", bool IsFateFarm = false)
{
    #region Properties

    public bool IsOverworld => this.IsZoneVisit ||
                               this.IsHuntTrain ||
                               this.IsFateFarm ||
                               this.IsInteraction;

    #endregion

    #region Methods

    public bool Mentions(string search)
    {
        return this.Name.Contains(search, StringComparison.OrdinalIgnoreCase) ||
               this.Place.Contains(search, StringComparison.OrdinalIgnoreCase);
    }

    #endregion
}

public sealed record LoginSession(long Started, long Ended, ulong? YourContentId, IReadOnlyList<SessionEntry> Entries)
{
    #region Properties

    public int AreaCount => this.Entries.Where(e => e.IsZoneVisit)
                                        .Select(e => e.Name)
                                        .Distinct()
                                        .Count();

    #endregion

    #region Methods

    public bool Mentions(string search)
    {
        return this.Entries.Any(e => e.Mentions(search));
    }

    #endregion
}

public static class LoginSessions
{
    #region Properties

    public static int Version { get; private set; }

    #endregion

    #region Methods

    public static void Changed()
    {
        Version++;
    }

    public static bool Delete(IReadOnlyCollection<int> encounter_ids)
    {
        var inProgressId = ServiceContext.EncounterService.CurrentEncounter?.Id;
        var ids = encounter_ids.Where(i => i != inProgressId)
                               .ToList();
        if (ids.Count == 0 ||
            !PlayerEncounterService.DeleteEncountersForEveryone(ids))
        {
            return false;
        }

        Version++;
        return true;
    }

    public static List<int> OverworldIds(LoginSession session)
    {
        return session.Entries.Where(e => e.IsOverworld)
                              .Select(e => e.Id)
                              .ToList();
    }

    public static List<LoginSession> Load()
    {
        var interactionNames = Interactions.NamesByEncounter();
        return PlayerEncounterService.GetEncounterListRows()
            .Where(r => r.session_started != null)
            .GroupBy(r => r.session_started!.Value)
            .Select(r => ToSession(r, interactionNames))
            .OfType<LoginSession>()
            .OrderByDescending(s => s.Started)
            .ToList();
    }

    private static LoginSession? ToSession(IGrouping<long, EncounterListRow> rows, Dictionary<int, string> interaction_names)
    {
        var entries = rows.Select(r => ToEntry(r, interaction_names))
                          .OfType<SessionEntry>()
                          .OrderBy(e => e.Created)
                          .ToList();
        if (!entries.Any(e => e.IsOverworld))
        {
            return null;
        }

        var contentId = rows.Select(r => r.your_content_id)
                            .FirstOrDefault(i => i != null);
        return new LoginSession(rows.Key, entries.Max(e => e.Ended), (ulong?)contentId, entries);
    }

    private static SessionEntry? ToEntry(EncounterListRow row, Dictionary<int, string> interaction_names)
    {
        var territoryId = (uint)row.territory_type_id;
        var ended = row.ended == 0 ? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() : row.ended;
        if (row.hunt_train != 0)
        {
            return new SessionEntry(row.id, row.created, ended, territoryId, row.hunt_label ?? HuntTrainLabel.Name, false, true);
        }

        if (row.fate_farm != 0)
        {
            return new SessionEntry(row.id, row.created, ended, territoryId, FateLabel.AllName, false, false, Place: FateFarms.ZoneNames(row.id), IsFateFarm: true);
        }

        if (row.interaction != 0)
        {
            return new SessionEntry(row.id, row.created, ended, territoryId, interaction_names.GetValueOrDefault(row.id, string.Empty), false, false, (uint?)row.world_id, true, ZoneVisitNames.Name(territoryId, row.ward));
        }

        if (row.zone_visit != 0)
        {
            return new SessionEntry(row.id, row.created, ended, territoryId, ZoneVisitNames.Name(territoryId, row.ward), true, false, (uint?)row.world_id);
        }

        if (!Sheets.Locations.TryGetValue(territoryId, out var location) ||
            !location.LocationType.IsDuty())
        {
            return null;
        }

        var name = DeepDungeonSets.RunName(territoryId) ?? location.GetName();
        return new SessionEntry(row.id, row.created, ended, territoryId, string.IsNullOrEmpty(name) ? PanelLabels.UnknownDuty : name, false, false);
    }

    #endregion
}
