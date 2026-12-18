using System.Collections.Generic;

namespace HaveWeMet;

public static class EncounterRatings
{
    #region Fields

    private static Dictionary<int, EncounterRating>? ByEncounterId;

    #endregion

    #region Properties

    public static int Version { get; private set; }

    #endregion

    #region Methods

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
