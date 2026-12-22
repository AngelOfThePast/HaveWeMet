using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class EncounterMerger
{
    #region Methods

    public static Dictionary<int, int> Move(int from_encounter_id, int into_encounter_id)
    {
        var players = RepositoryContext.PlayerEncounterRepository;
        var kept = (players.GetAllByEncounterId(into_encounter_id) ?? []).ToDictionary(p => p.PlayerId);
        var replacedIds = new Dictionary<int, int>();
        foreach (var moving in players.GetAllByEncounterId(from_encounter_id) ?? [])
        {
            if (!kept.TryGetValue(moving.PlayerId, out var keep))
            {
                players.MoveToEncounter(moving.Id, into_encounter_id);
                continue;
            }

            foreach (var jobId in moving.AllJobIds)
            {
                players.AddJob(keep.Id, jobId);
            }

            foreach (var pair in moving.JobPairs)
            {
                players.AddJobPair(keep.Id, pair);
            }

            players.SetMarkers(keep.Id, keep.MarkerIds.Union(moving.MarkerIds));
            players.MergeInto(moving.Id, keep.Id);
            if (ServiceContext.PlayerCacheService.GetPlayer(moving.PlayerId) is { SeenCount: > 0 } movedPlayer)
            {
                movedPlayer.SeenCount -= 1;
            }

            replacedIds[moving.Id] = keep.Id;
        }

        RepositoryContext.EncounterEventRepository.MoveToEncounter(from_encounter_id, into_encounter_id);
        RepositoryContext.EncounterRepository.DeleteEncountersWithRelations([from_encounter_id]);
        return replacedIds;
    }

    public static void AddYourDetails(Encounter from, Encounter into)
    {
        into.YourContentId ??= from.YourContentId;
        into.PartyFinderMessage ??= from.PartyFinderMessage;
        into.PartyFinderObjective ??= from.PartyFinderObjective;
        into.PartyFinderTags ??= from.PartyFinderTags;
        into.PartyFinderListingId ??= from.PartyFinderListingId;
        into.YourJobIds = into.YourJobIds.Union(from.YourJobIds)
                                         .ToList();
        into.YourJobPairs = into.YourJobPairs.Union(from.YourJobPairs)
                                             .ToList();
        into.YourDeaths = into.YourDeaths is null &&
                          from.YourDeaths is null ? null : (into.YourDeaths ?? 0) + (from.YourDeaths ?? 0);
        into.Wipes = (into.Wipes ?? 0) + (from.Wipes ?? 0);
    }

    #endregion
}
