using System;
using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Data;
using HaveWeMet.Extensions;
using HaveWeMet.Domain;
using HaveWeMet.Infrastructure;
using HaveWeMet.Windows.Components;

namespace HaveWeMet.Windows.Main.Components;

public sealed record SessionEntry(int Id, long Created, long Ended, uint TerritoryId, string Name, bool IsZoneVisit, bool IsHuntTrain, uint? WorldId = null, bool IsInteraction = false, string Place = "", bool IsFateFarm = false)
{
    #region Properties

    public bool IsOverworld => IsZoneVisit || IsHuntTrain || IsFateFarm || IsInteraction;

    #endregion

    #region Methods

    public bool Mentions(string search) => Name.Contains(search, StringComparison.OrdinalIgnoreCase) || Place.Contains(search, StringComparison.OrdinalIgnoreCase);

    #endregion
}

public sealed record LoginSession(long Started, long Ended, ulong? YourContentId, IReadOnlyList<SessionEntry> Entries)
{
    #region Properties

    public int AreaCount => Entries.Where(entry => entry.IsZoneVisit).Select(entry => entry.Name).Distinct().Count();

    #endregion

    #region Methods

    public bool Mentions(string search) => Entries.Any(entry => entry.Mentions(search));

    #endregion
}

public static class LoginSessions
{
    #region Properties

    public static int Version { get; private set; }

    #endregion

    #region Methods

    public static void Changed() => Version++;

    public static bool Delete(IReadOnlyCollection<int> encounterIds)
    {
        var inProgressId = ServiceContext.EncounterService.CurrentEncounter?.Id;
        var ids = encounterIds.Where(id => id != inProgressId).ToList();
        if (ids.Count == 0 || !PlayerEncounterService.DeleteEncountersForEveryone(ids))
        {
            return false;
        }

        Version++;
        return true;
    }

    public static List<int> OverworldIds(LoginSession session) =>
        session.Entries.Where(entry => entry.IsOverworld).Select(entry => entry.Id).ToList();

    public static List<LoginSession> Load()
    {
        var interactionNames = Interactions.NamesByEncounter();
        return PlayerEncounterService.GetEncounterListRows()
            .Where(row => row.session_started != null)
            .GroupBy(row => row.session_started!.Value)
            .Select(rows => ToSession(rows, interactionNames))
            .OfType<LoginSession>()
            .OrderByDescending(session => session.Started)
            .ToList();
    }

    private static LoginSession? ToSession(IGrouping<long, EncounterListRow> rows, Dictionary<int, string> interactionNames)
    {
        var entries = rows.Select(row => ToEntry(row, interactionNames)).OfType<SessionEntry>().OrderBy(entry => entry.Created).ToList();
        if (!entries.Any(entry => entry.IsOverworld))
        {
            return null;
        }

        var contentId = rows.Select(row => row.your_content_id).FirstOrDefault(id => id != null);
        return new LoginSession(rows.Key, entries.Max(entry => entry.Ended), (ulong?)contentId, entries);
    }

    private static SessionEntry? ToEntry(EncounterListRow row, Dictionary<int, string> interactionNames)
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
            return new SessionEntry(row.id, row.created, ended, territoryId, interactionNames.GetValueOrDefault(row.id, string.Empty), false, false, (uint?)row.world_id, true, ZoneVisitNames.Name(territoryId, row.ward));
        }

        if (row.zone_visit != 0)
        {
            return new SessionEntry(row.id, row.created, ended, territoryId, ZoneVisitNames.Name(territoryId, row.ward), true, false, (uint?)row.world_id);
        }

        if (!Sheets.Locations.TryGetValue(territoryId, out var location) || !location.LocationType.IsDuty())
        {
            return null;
        }

        var name = DeepDungeonSets.RunName(territoryId) ?? location.GetName();
        return new SessionEntry(row.id, row.created, ended, territoryId, string.IsNullOrEmpty(name) ? PanelLabels.UnknownDuty : name, false, false);
    }

    #endregion
}
