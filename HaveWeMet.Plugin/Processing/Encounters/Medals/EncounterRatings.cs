using System.Collections.Generic;

namespace HaveWeMet;

public static class EncounterRatings
{
    #region Properties

    private static Dictionary<int, EncounterRating>? ByEncounterId { get; set; }

    public static int Version { get; private set; }

    #endregion

    #region Get

    public static EncounterRating Of(int encounter_id)
    {
        ByEncounterId ??= RepositoryContext.EncounterRepository.GetRatings();
        return ByEncounterId.GetValueOrDefault(encounter_id);
    }

    public static void Forget()
    {
        ByEncounterId = null;
        Version++;
    }

    #endregion
}
