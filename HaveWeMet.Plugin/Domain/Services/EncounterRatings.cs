using System.Collections.Generic;
using HaveWeMet.Models;
using HaveWeMet.Infrastructure;

namespace HaveWeMet.Domain;

public static class EncounterRatings
{
    #region Fields

    private static Dictionary<int, EncounterRating>? ByEncounterId;

    #endregion

    #region Properties

    public static int Version { get; private set; }

    #endregion

    #region Methods

    public static EncounterRating Of(int encounterId)
    {
        ByEncounterId ??= RepositoryContext.EncounterRepository.GetRatings();
        return ByEncounterId.GetValueOrDefault(encounterId);
    }

    public static void Forget()
    {
        ByEncounterId = null;
        Version++;
    }

    #endregion
}
