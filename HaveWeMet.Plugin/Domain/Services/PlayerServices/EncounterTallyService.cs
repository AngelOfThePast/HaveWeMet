using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;
using HaveWeMet.Windows.Components;

namespace HaveWeMet.Domain;

public static class EncounterTallyService
{
    public static void LoadAll(IEnumerable<Player> players)
    {
        var rowsByPlayer = RepositoryContext.PlayerEncounterRepository.GetEncounterTallies().ToLookup(row => row.player_id);
        foreach (var player in players)
            player.EncounterTallies = Build(rowsByPlayer[player.Id]);
    }

    public static void Record(Player player, uint jobId, uint territoryId, long seenAt) =>
        Add(player.EncounterTallies, jobId, territoryId, 1, seenAt);

    private static EncounterTallies Build(IEnumerable<EncounterTallyRow> rows)
    {
        var tallies = new EncounterTallies();
        foreach (var row in rows)
            Add(tallies, (uint)row.job_id, (uint)row.territory_type_id, row.seen, row.last_seen);

        return tallies;
    }

    private static void Add(EncounterTallies tallies, uint jobId, uint territoryId, int count, long lastSeen)
    {
        if (jobId != 0)
            EncounterTallies.Add(tallies.Jobs, JobRoleData.ResolveJob(jobId), count, lastSeen);

        if (DefaultTagCatalog.DutyTypeId(territoryId) is { } dutyTypeId)
            EncounterTallies.Add(tallies.DutyTypes, dutyTypeId, count, lastSeen);
    }
}
