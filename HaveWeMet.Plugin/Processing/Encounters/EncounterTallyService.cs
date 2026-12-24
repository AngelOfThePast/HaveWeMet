using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class EncounterTallyService
{
    #region Get

    public static void LoadAll(IEnumerable<Player> players)
    {
        var talliesByPlayer = RepositoryContext.PlayerEncounterRepository.GetEncounterTallies().ToLookup(r => r.player_id);
        var dutiesByCharacter = EncounterService.GetCharacterDuties().ToLookup(r => (ulong)r.content_id);
        var raidsByPlayer = RepositoryContext.EncounterEventRepository.GetPlayerJobsInEvents(FieldOpEvents.RaidTypes).ToLookup(r => r.Owner);
        var raidsByCharacter = RepositoryContext.EncounterEventRepository.GetYourJobsInEvents(FieldOpEvents.RaidTypes).ToLookup(r => r.Owner);
        var visitEventsByPlayer = RepositoryContext.EncounterEventRepository.GetPlayerJobsInEvents(FieldOpEvents.VisitEventTypes).ToLookup(v => v.Owner);
        var visitEventsByCharacter = RepositoryContext.EncounterEventRepository.GetYourJobsInEvents(FieldOpEvents.VisitEventTypes).ToLookup(v => v.Owner);
        var yourContentIds = LocalPlayerService.GetLocalPlayers().Select(c => c.ContentId)
                                                                 .ToHashSet();
        foreach (var player in players)
        {
            // Your own duties are counted from your encounters below, and only some of them also list you as a player.
            var isYourCharacter = yourContentIds.Contains(player.ContentId);
            player.EncounterTallies = isYourCharacter ? new EncounterTallies() : Build(talliesByPlayer[player.Id]);
            AddJobLists(player.EncounterTallies, FieldOpEvents.EachRaid(raidsByPlayer[player.Id]));
            AddJobLists(player.EncounterTallies, FieldOpEvents.EachVisit(visitEventsByPlayer[player.Id]));
            if (player.ContentId != 0)
            {
                AddYourDuties(player.EncounterTallies, dutiesByCharacter[player.ContentId]);
                AddJobLists(player.EncounterTallies, FieldOpEvents.EachRaid(raidsByCharacter[player.ContentId]));
                AddJobLists(player.EncounterTallies, FieldOpEvents.EachVisit(visitEventsByCharacter[player.ContentId]));
            }
        }
    }

    private static void AddYourDuties(EncounterTallies tallies, IEnumerable<CharacterEncounterDTO> your_duties)
    {
        foreach (var characterDuty in your_duties)
        {
            var territoryId = (uint)characterDuty.territory_type_id;
            AddDutyType(tallies, territoryId, characterDuty.count, characterDuty.last_played);
            foreach (var jobId in characterDuty.JobIds)
            {
                AddJob(tallies, jobId, territoryId, characterDuty.count, characterDuty.last_played);
            }
        }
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

    private static EncounterTallies Build(IEnumerable<EncounterTallyDTO> job_tallies)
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

    #endregion

    #region Add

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

    public static void RecordEventJob(Player seen_player, uint job_id, long seen_at) => AddJobTo(seen_player.EncounterTallies.Jobs, job_id, 1, seen_at);

    #endregion

    #region Update

    public static void Recount(IEnumerable<int> player_ids)
    {
        var recountedPlayers = player_ids.Select(ServiceContext.PlayerDataService.GetPlayer)
                                         .OfType<Player>()
                                         .ToList();
        if (recountedPlayers.Count == 0)
        {
            return;
        }

        LoadAll(recountedPlayers);
        foreach (var recountedPlayer in recountedPlayers)
        {
            ServiceContext.PlayerCacheService.PopulateDerivedFields(recountedPlayer);
        }
    }

    #endregion

    #region Helpers

    private static void AddOverworldEvent(EncounterTallies tallies, uint duty_type_id, uint job_id, int count, long last_seen)
    {
        EncounterTallies.Add(tallies.DutyTypes, duty_type_id, count, last_seen);
        AddJobTo(tallies.FieldOpJobs, job_id, count, last_seen);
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
        var dutyTypeId = DefaultTagCatalog.DutyTypeId(territory_id);
        if (dutyTypeId != null)
        {
            EncounterTallies.Add(tallies.DutyTypes, dutyTypeId.Value, count, last_seen);
        }
    }

    #endregion
}
