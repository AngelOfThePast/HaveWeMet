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
        var raidsByPlayer = RepositoryContext.EncounterEventRepository.GetPlayerJobsInEvents(EncounterEventType.FieldOpRaid).ToLookup(raid => raid.PlayerId);
        var raidsByCharacter = RepositoryContext.EncounterEventRepository.GetYourJobsInEvents(EncounterEventType.FieldOpRaid).ToLookup(raid => raid.ContentId);
        foreach (var player in players)
        {
            player.EncounterTallies = Build(rowsByPlayer[player.Id]);
            AddRaids(player.EncounterTallies, raidsByPlayer[player.Id].Select(raid => (raid.JobIds, raid.Started)));
            if (player.ContentId == 0)
                continue;

            AddCharacterRows(player.EncounterTallies, rowsByCharacter[player.ContentId]);
            AddRaids(player.EncounterTallies, raidsByCharacter[player.ContentId].Select(raid => (raid.JobIds, raid.Started)));
        }
    }

    public static void Record(Player player, uint jobId, uint territoryId, long seenAt) =>
        Add(player.EncounterTallies, jobId, territoryId, 1, seenAt);

    public static void RecordRaid(Player player, uint jobId, long seenAt) =>
        AddJobTo(player.EncounterTallies.Jobs, jobId, 1, seenAt);

    private static void AddRaids(EncounterTallies tallies, IEnumerable<(List<uint> JobIds, long Started)> raids)
    {
        foreach (var (jobIds, started) in raids)
            foreach (var jobId in jobIds)
                AddJobTo(tallies.Jobs, jobId, 1, started);
    }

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
            var territoryId = (uint)row.territory_type_id;
            AddDutyType(tallies, territoryId, row.count, row.last_played);
            foreach (var jobId in row.JobIds)
                AddJob(tallies, jobId, territoryId, row.count, row.last_played);
        }
    }

    private static void Add(EncounterTallies tallies, uint jobId, uint territoryId, int count, long lastSeen)
    {
        AddJob(tallies, jobId, territoryId, count, lastSeen);
        AddDutyType(tallies, territoryId, count, lastSeen);
    }

    private static void AddJob(EncounterTallies tallies, uint jobId, uint territoryId, int count, long lastSeen) =>
        AddJobTo(DutyCategories.IsFieldOpVisit(territoryId) ? tallies.FieldOpJobs : tallies.Jobs, jobId, count, lastSeen);

    private static void AddJobTo(Dictionary<uint, SeenTally> jobs, uint jobId, int count, long lastSeen)
    {
        if (jobId != 0)
            EncounterTallies.Add(jobs, JobRoleData.ResolveJob(jobId), count, lastSeen);
    }

    private static void AddDutyType(EncounterTallies tallies, uint territoryId, int count, long lastSeen)
    {
        if (DefaultTagCatalog.DutyTypeId(territoryId) is { } dutyTypeId)
            EncounterTallies.Add(tallies.DutyTypes, dutyTypeId, count, lastSeen);
    }
}
