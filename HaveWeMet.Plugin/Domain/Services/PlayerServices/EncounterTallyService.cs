using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Data;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;
using HaveWeMet.Windows.Components;

namespace HaveWeMet.Domain;

public static class EncounterTallyService
{
    #region Methods

    public static void LoadAll(IEnumerable<Player> players)
    {
        var rowsByPlayer = RepositoryContext.PlayerEncounterRepository.GetEncounterTallies().ToLookup(row => row.player_id);
        var rowsByCharacter = EncounterService.GetCharacterDutyRows().ToLookup(row => (ulong)row.content_id);
        var raidsByPlayer = RepositoryContext.EncounterEventRepository.GetPlayerJobsInEvents(FieldOpEvents.RaidTypes).ToLookup(raid => raid.Owner);
        var raidsByCharacter = RepositoryContext.EncounterEventRepository.GetYourJobsInEvents(FieldOpEvents.RaidTypes).ToLookup(raid => raid.Owner);
        var visitEventsByPlayer = RepositoryContext.EncounterEventRepository.GetPlayerJobsInEvents(FieldOpEvents.VisitEventTypes).ToLookup(visitEvent => visitEvent.Owner);
        var visitEventsByCharacter = RepositoryContext.EncounterEventRepository.GetYourJobsInEvents(FieldOpEvents.VisitEventTypes).ToLookup(visitEvent => visitEvent.Owner);
        foreach (var player in players)
        {
            player.EncounterTallies = Build(rowsByPlayer[player.Id]);
            AddJobLists(player.EncounterTallies, FieldOpEvents.EachRaid(raidsByPlayer[player.Id]));
            AddJobLists(player.EncounterTallies, FieldOpEvents.EachVisit(visitEventsByPlayer[player.Id]));
            if (player.ContentId == 0)
            {
                continue;
            }

            AddCharacterRows(player.EncounterTallies, rowsByCharacter[player.ContentId]);
            AddJobLists(player.EncounterTallies, FieldOpEvents.EachRaid(raidsByCharacter[player.ContentId]));
            AddJobLists(player.EncounterTallies, FieldOpEvents.EachVisit(visitEventsByCharacter[player.ContentId]));
        }
    }

    public static void Record(Player player, uint jobId, uint territoryId, long seenAt) =>
        Add(player.EncounterTallies, jobId, territoryId, 1, seenAt);

    public static void RecordHunt(Player player, uint jobId, long seenAt) =>
        AddOverworldEvent(player.EncounterTallies, DefaultTagCatalog.HuntDutyTypeId, jobId, 1, seenAt);

    public static void RecordFate(Player player, uint jobId, long seenAt) =>
        AddOverworldEvent(player.EncounterTallies, DefaultTagCatalog.FateDutyTypeId, jobId, 1, seenAt);

    private static void AddOverworldEvent(EncounterTallies tallies, uint dutyTypeId, uint jobId, int count, long lastSeen)
    {
        EncounterTallies.Add(tallies.DutyTypes, dutyTypeId, count, lastSeen);
        AddJobTo(tallies.FieldOpJobs, jobId, count, lastSeen);
    }

    public static void RecordEventJob(Player player, uint jobId, long seenAt) =>
        AddJobTo(player.EncounterTallies.Jobs, jobId, 1, seenAt);

    private static void AddJobLists(EncounterTallies tallies, IEnumerable<(List<uint> JobIds, long Started)> jobLists)
    {
        foreach (var (jobIds, started) in jobLists)
        {
            foreach (var jobId in jobIds)
            {
                AddJobTo(tallies.Jobs, jobId, 1, started);
            }
        }
    }

    private static EncounterTallies Build(IEnumerable<EncounterTallyRow> rows)
    {
        var tallies = new EncounterTallies();
        foreach (var row in rows)
        {
            if (row.hunt_train != 0)
            {
                AddOverworldEvent(tallies, DefaultTagCatalog.HuntDutyTypeId, (uint)row.job_id, row.seen, row.last_seen);
            }
            else if (row.fate_farm != 0)
            {
                AddOverworldEvent(tallies, DefaultTagCatalog.FateDutyTypeId, (uint)row.job_id, row.seen, row.last_seen);
            }
            else
            {
                Add(tallies, (uint)row.job_id, (uint)row.territory_type_id, row.seen, row.last_seen);
            }
        }

        return tallies;
    }

    private static void AddCharacterRows(EncounterTallies tallies, IEnumerable<CharacterEncounterRow> rows)
    {
        foreach (var row in rows)
        {
            var territoryId = (uint)row.territory_type_id;
            AddDutyType(tallies, territoryId, row.count, row.last_played);
            foreach (var jobId in row.JobIds)
            {
                AddJob(tallies, jobId, territoryId, row.count, row.last_played);
            }
        }
    }

    private static void Add(EncounterTallies tallies, uint jobId, uint territoryId, int count, long lastSeen)
    {
        AddJob(tallies, jobId, territoryId, count, lastSeen);
        AddDutyType(tallies, territoryId, count, lastSeen);
    }

    private static void AddJob(EncounterTallies tallies, uint jobId, uint territoryId, int count, long lastSeen)
    {
        if (DutyCategories.IsFieldOpVisit(territoryId))
        {
            AddJobTo(tallies.FieldOpJobs, jobId, count, lastSeen);
        }
        else if (Sheets.Locations.GetValueOrDefault(territoryId)?.LocationType == LocationType.Overworld)
        {
            AddJobTo(tallies.PasserbyJobs, jobId, count, lastSeen);
        }
        else
        {
            AddJobTo(tallies.Jobs, jobId, count, lastSeen);
        }
    }

    private static void AddJobTo(Dictionary<uint, SeenTally> jobs, uint jobId, int count, long lastSeen)
    {
        if (jobId != 0)
        {
            EncounterTallies.Add(jobs, JobRoleData.ResolveJob(jobId), count, lastSeen);
        }
    }

    private static void AddDutyType(EncounterTallies tallies, uint territoryId, int count, long lastSeen)
    {
        if (DefaultTagCatalog.DutyTypeId(territoryId) is { } dutyTypeId)
        {
            EncounterTallies.Add(tallies.DutyTypes, dutyTypeId, count, lastSeen);
        }
    }

    #endregion
}
