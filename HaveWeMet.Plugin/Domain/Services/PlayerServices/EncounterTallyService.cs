using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class EncounterTallyService
{
    #region Methods

    public static void LoadAll(IEnumerable<Player> players)
    {
        var rowsByPlayer = RepositoryContext.PlayerEncounterRepository.GetEncounterTallies().ToLookup(r => r.player_id);
        var rowsByCharacter = EncounterService.GetCharacterDutyRows().ToLookup(r => (ulong)r.content_id);
        var raidsByPlayer = RepositoryContext.EncounterEventRepository.GetPlayerJobsInEvents(FieldOpEvents.RaidTypes).ToLookup(r => r.Owner);
        var raidsByCharacter = RepositoryContext.EncounterEventRepository.GetYourJobsInEvents(FieldOpEvents.RaidTypes).ToLookup(r => r.Owner);
        var visitEventsByPlayer = RepositoryContext.EncounterEventRepository.GetPlayerJobsInEvents(FieldOpEvents.VisitEventTypes).ToLookup(v => v.Owner);
        var visitEventsByCharacter = RepositoryContext.EncounterEventRepository.GetYourJobsInEvents(FieldOpEvents.VisitEventTypes).ToLookup(v => v.Owner);
        foreach (var player in players)
        {
            player.EncounterTallies = Build(rowsByPlayer[player.Id]);
            AddJobLists(player.EncounterTallies, FieldOpEvents.EachRaid(raidsByPlayer[player.Id]));
            AddJobLists(player.EncounterTallies, FieldOpEvents.EachVisit(visitEventsByPlayer[player.Id]));
            if (player.ContentId == 0)
            {
                continue;
            }

            var tallies = player.EncounterTallies;
            var jobTallies = rowsByCharacter[player.ContentId];
            foreach (var jobTally in jobTallies)
            {
                var territoryId = (uint)jobTally.territory_type_id;
                AddDutyType(tallies, territoryId, jobTally.count, jobTally.last_played);
                foreach (var jobId in jobTally.JobIds)
                {
                    AddJob(tallies, jobId, territoryId, jobTally.count, jobTally.last_played);
                }
            }

            AddJobLists(player.EncounterTallies, FieldOpEvents.EachRaid(raidsByCharacter[player.ContentId]));
            AddJobLists(player.EncounterTallies, FieldOpEvents.EachVisit(visitEventsByCharacter[player.ContentId]));
        }
    }

    public static void Record(Player seen_player, uint job_id, uint territory_id, long seen_at)
    {
        Add(seen_player.EncounterTallies, job_id, territory_id, 1, seen_at);
    }

    public static void RecordHunt(Player seen_player, uint job_id, long seen_at)
    {
        AddOverworldEvent(seen_player.EncounterTallies, DefaultTagCatalog.HuntDutyTypeId, job_id, 1, seen_at);
    }

    public static void RecordFate(Player seen_player, uint job_id, long seen_at)
    {
        AddOverworldEvent(seen_player.EncounterTallies, DefaultTagCatalog.FateDutyTypeId, job_id, 1, seen_at);
    }

    private static void AddOverworldEvent(EncounterTallies tallies, uint duty_type_id, uint job_id, int count, long last_seen)
    {
        EncounterTallies.Add(tallies.DutyTypes, duty_type_id, count, last_seen);
        AddJobTo(tallies.FieldOpJobs, job_id, count, last_seen);
    }

    public static void RecordEventJob(Player seen_player, uint job_id, long seen_at)
    {
        AddJobTo(seen_player.EncounterTallies.Jobs, job_id, 1, seen_at);
    }

    private static void AddJobLists(EncounterTallies tallies, IEnumerable<(List<uint> JobIds, long Started)> job_lists)
    {
        foreach (var (jobIds, started) in job_lists)
        {
            foreach (var jobId in jobIds)
            {
                AddJobTo(tallies.Jobs, jobId, 1, started);
            }
        }
    }

    private static EncounterTallies Build(IEnumerable<EncounterTallyRow> job_tallies)
    {
        var tallies = new EncounterTallies();
        foreach (var jobTally in job_tallies)
        {
            if (jobTally.hunt_train != 0)
            {
                AddOverworldEvent(tallies, DefaultTagCatalog.HuntDutyTypeId, (uint)jobTally.job_id, jobTally.seen, jobTally.last_seen);
            }
            else if (jobTally.fate_farm != 0)
            {
                AddOverworldEvent(tallies, DefaultTagCatalog.FateDutyTypeId, (uint)jobTally.job_id, jobTally.seen, jobTally.last_seen);
            }
            else
            {
                Add(tallies, (uint)jobTally.job_id, (uint)jobTally.territory_type_id, jobTally.seen, jobTally.last_seen);
            }
        }

        return tallies;
    }

    private static void Add(EncounterTallies tallies, uint job_id, uint territory_id, int count, long last_seen)
    {
        AddJob(tallies, job_id, territory_id, count, last_seen);
        AddDutyType(tallies, territory_id, count, last_seen);
    }

    private static void AddJob(EncounterTallies tallies, uint job_id, uint territory_id, int count, long last_seen)
    {
        if (DutyCategories.IsFieldOpVisit(territory_id))
        {
            AddJobTo(tallies.FieldOpJobs, job_id, count, last_seen);
        }
        else if (Sheets.TerritoryLookup.GetValueOrDefault(territory_id)?.LocationType == LocationType.Overworld)
        {
            AddJobTo(tallies.PasserbyJobs, job_id, count, last_seen);
        }
        else
        {
            AddJobTo(tallies.Jobs, job_id, count, last_seen);
        }
    }

    private static void AddJobTo(Dictionary<uint, SeenTally> jobs, uint job_id, int count, long last_seen)
    {
        if (job_id != 0)
        {
            EncounterTallies.Add(jobs, JobRoleLookup.ResolveJob(job_id), count, last_seen);
        }
    }

    private static void AddDutyType(EncounterTallies tallies, uint territory_id, int count, long last_seen)
    {
        if (DefaultTagCatalog.DutyTypeId(territory_id) is { } dutyTypeId)
        {
            EncounterTallies.Add(tallies.DutyTypes, dutyTypeId, count, last_seen);
        }
    }

    #endregion
}
