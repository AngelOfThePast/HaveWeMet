using System;
using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Data;
using HaveWeMet.Extensions;
using HaveWeMet.Domain;
using HaveWeMet.Infrastructure;
using HaveWeMet.Windows.Components;

namespace HaveWeMet.Windows.Main.Components;

public sealed record SessionEntry(int Id, long Created, long Ended, uint TerritoryId, string Name, bool IsZoneVisit, bool IsHuntTrain, uint? WorldId = null);

public sealed record LoginSession(long Started, long Ended, ulong? YourContentId, IReadOnlyList<SessionEntry> Entries)
{
    public int AreaCount => Entries.Where(entry => entry.IsZoneVisit).Select(entry => entry.Name).Distinct().Count();

    public bool Mentions(string search) => Entries.Any(entry => entry.Name.Contains(search, StringComparison.OrdinalIgnoreCase));
}

public static class LoginSessions
{
    public static int Version { get; private set; }

    public static void Changed() => Version++;

    public static bool Delete(IReadOnlyCollection<int> encounterIds)
    {
        var inProgressId = ServiceContext.EncounterService.CurrentEncounter?.Id;
        var ids = encounterIds.Where(id => id != inProgressId).ToList();
        if (ids.Count == 0 || !PlayerEncounterService.DeleteEncountersForEveryone(ids))
            return false;

        Version++;
        return true;
    }

    public static List<int> OverworldIds(LoginSession session) =>
        session.Entries.Where(entry => entry.IsZoneVisit || entry.IsHuntTrain).Select(entry => entry.Id).ToList();

    public static List<LoginSession> Load() =>
        PlayerEncounterService.GetEncounterListRows()
            .Where(row => row.session_started != null)
            .GroupBy(row => row.session_started!.Value)
            .Select(ToSession)
            .OfType<LoginSession>()
            .OrderByDescending(session => session.Started)
            .ToList();

    private static LoginSession? ToSession(IGrouping<long, EncounterListRow> rows)
    {
        var entries = rows.Select(ToEntry).OfType<SessionEntry>().OrderBy(entry => entry.Created).ToList();
        if (!entries.Any(entry => entry.IsZoneVisit || entry.IsHuntTrain))
            return null;

        var contentId = rows.Select(row => row.your_content_id).FirstOrDefault(id => id != null);
        return new LoginSession(rows.Key, entries.Max(entry => entry.Ended), (ulong?)contentId, entries);
    }

    private static SessionEntry? ToEntry(EncounterListRow row)
    {
        var territoryId = (uint)row.territory_type_id;
        var ended = row.ended == 0 ? DateTimeOffset.UtcNow.ToUnixTimeMilliseconds() : row.ended;
        if (row.hunt_train != 0)
            return new SessionEntry(row.id, row.created, ended, territoryId, row.hunt_label ?? HuntTrainLabel.Name, false, true);
        if (row.zone_visit != 0)
            return new SessionEntry(row.id, row.created, ended, territoryId, ZoneVisitNames.Name(territoryId, row.ward), true, false, (uint?)row.world_id);
        if (!Sheets.Locations.TryGetValue(territoryId, out var location) || !location.LocationType.IsDuty())
            return null;

        var name = DeepDungeonSets.RunName(territoryId) ?? location.GetName();
        return new SessionEntry(row.id, row.created, ended, territoryId, string.IsNullOrEmpty(name) ? PanelLabels.UnknownDuty : name, false, false);
    }
}
