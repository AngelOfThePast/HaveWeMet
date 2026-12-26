using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class EncounterMerger
{
    #region Update

    public static Dictionary<int, int> Move(int from_encounter_id, int into_encounter_id)
    {
        var players = RepositoryContext.PlayerEncounterRepository;
        var keptVisits = players.GetAllByEncounterId(into_encounter_id).ToDictionary(p => p.PlayerId);
        var replacedIds = new Dictionary<int, int>();
        foreach (var movedVisit in players.GetAllByEncounterId(from_encounter_id))
        {
            if (keptVisits.TryGetValue(movedVisit.PlayerId, out var keptVisit))
            {
                MergeVisit(movedVisit, keptVisit);
                replacedIds[movedVisit.Id] = keptVisit.Id;
            }
            else
            {
                players.MoveToEncounter(movedVisit.Id, into_encounter_id);
            }
        }

        RepositoryContext.EncounterEventRepository.MoveToEncounter(from_encounter_id, into_encounter_id);
        RepositoryContext.EncounterRepository.MoveMemory(from_encounter_id, into_encounter_id);
        PinnedRuns.Forget();
        EncounterRatings.Forget();
        RepositoryContext.EncounterRepository.DeleteEncountersWithRelations([from_encounter_id]);
        EncounterTallyService.Recount(keptVisits.Values.Where(v => replacedIds.ContainsValue(v.Id)).Select(v => v.PlayerId));
        return replacedIds;
    }

    private static void MergeVisit(PlayerEncounter moved_visit, PlayerEncounter kept_visit)
    {
        var players = RepositoryContext.PlayerEncounterRepository;
        foreach (var jobId in moved_visit.AllJobIds)
        {
            players.AddJob(kept_visit.Id, jobId);
        }

        foreach (var pair in moved_visit.JobPairs)
        {
            players.AddJobPair(kept_visit.Id, pair);
        }

        players.SetMarkers(kept_visit.Id, kept_visit.MarkerIds.Union(moved_visit.MarkerIds));
        players.MergeInto(moved_visit.Id, kept_visit.Id);
        var movedPlayer = ServiceContext.PlayerCacheService.GetPlayer(moved_visit.PlayerId);
        if (movedPlayer?.SeenCount > 0)
        {
            movedPlayer.SeenCount -= 1;
        }
    }

    public static void AddYourDetails(Encounter from, Encounter into)
    {
        into.Cleared |= from.Cleared;
        into.YourContentId ??= from.YourContentId;
        into.PartyFinderMessage ??= from.PartyFinderMessage;
        into.PartyFinderObjective ??= from.PartyFinderObjective;
        into.PartyFinderTags ??= from.PartyFinderTags;
        into.PartyFinderListingId ??= from.PartyFinderListingId;
        into.YourJobIds = into.YourJobIds.Union(from.YourJobIds)
                                         .ToList();
        into.YourJobPairs = into.YourJobPairs.Union(from.YourJobPairs)
                                             .ToList();
        var hasDeaths = into.YourDeaths != null || from.YourDeaths != null;
        into.YourDeaths = hasDeaths ? (into.YourDeaths ?? 0) + (from.YourDeaths ?? 0) : null;
        into.Wipes = (into.Wipes ?? 0) + (from.Wipes ?? 0);
    }

    #endregion
}
