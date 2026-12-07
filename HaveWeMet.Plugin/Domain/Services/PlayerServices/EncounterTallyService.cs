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
        var rowsByCharacter = EncounterService.GetCharacterDutyRows().ToLookup(row => (ulong)row.content_id);
        foreach (var player in players)
        {
            player.EncounterTallies = Build(rowsByPlayer[player.Id]);
            if (player.ContentId != 0)
                AddCharacterRows(player.EncounterTallies, rowsByCharacter[player.ContentId]);
        }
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

    private static void AddCharacterRows(EncounterTallies tallies, IEnumerable<CharacterEncounterRow> rows)
    {
        foreach (var row in rows)
        {
            AddDutyType(tallies, (uint)row.territory_type_id, row.count, row.last_played);
            foreach (var jobId in row.JobIds)
                AddJob(tallies, jobId, row.count, row.last_played);
        }
    }

    private static void Add(EncounterTallies tallies, uint jobId, uint territoryId, int count, long lastSeen)
    {
        AddJob(tallies, jobId, count, lastSeen);
        AddDutyType(tallies, territoryId, count, lastSeen);
    }

    private static void AddJob(EncounterTallies tallies, uint jobId, int count, long lastSeen)
    {
        if (jobId != 0)
            EncounterTallies.Add(tallies.Jobs, JobRoleData.ResolveJob(jobId), count, lastSeen);
    }

    private static void AddDutyType(EncounterTallies tallies, uint territoryId, int count, long lastSeen)
    {
        if (DefaultTagCatalog.DutyTypeId(territoryId) is { } dutyTypeId)
            EncounterTallies.Add(tallies.DutyTypes, dutyTypeId, count, lastSeen);
    }
}
