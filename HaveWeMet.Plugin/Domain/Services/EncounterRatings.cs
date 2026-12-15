using System.Collections.Generic;
using HaveWeMet.Models;
using HaveWeMet.Infrastructure;

namespace HaveWeMet.Domain;

public static class EncounterRatings
{
    private static Dictionary<int, EncounterRating>? ByEncounterId;

    public static EncounterRating Of(int encounterId)
    {
        ByEncounterId ??= RepositoryContext.EncounterRepository.GetRatings();
        return ByEncounterId.GetValueOrDefault(encounterId);
    }

    public static int Version { get; private set; }

    public static void Forget()
    {
        ByEncounterId = null;
        Version++;
    }
}
