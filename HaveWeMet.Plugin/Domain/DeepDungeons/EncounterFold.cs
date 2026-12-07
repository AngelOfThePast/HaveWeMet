using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Infrastructure;

namespace HaveWeMet.Domain;

public static class EncounterFold
{
    public static Dictionary<int, int> Move(int fromEncounterId, int intoEncounterId)
    {
        var players = RepositoryContext.PlayerEncounterRepository;
        var kept = (players.GetAllByEncounterId(intoEncounterId) ?? []).ToDictionary(playerEncounter => playerEncounter.PlayerId);
        var replacedIds = new Dictionary<int, int>();
        foreach (var moving in players.GetAllByEncounterId(fromEncounterId) ?? [])
        {
            if (!kept.TryGetValue(moving.PlayerId, out var keep))
            {
                players.MoveToEncounter(moving.Id, intoEncounterId);
                continue;
            }

            foreach (var jobId in moving.AllJobIds)
                players.AddJob(keep.Id, jobId);

            players.SetMarkers(keep.Id, keep.MarkerIds.Union(moving.MarkerIds));
            players.MergeInto(moving.Id, keep.Id);
            replacedIds[moving.Id] = keep.Id;
        }

        RepositoryContext.EncounterEventRepository.MoveToEncounter(fromEncounterId, intoEncounterId);
        RepositoryContext.EncounterRepository.DeleteEncountersWithRelations([fromEncounterId]);
        return replacedIds;
    }
}
