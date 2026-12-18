using System;
using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Infrastructure;

namespace HaveWeMet.Domain;

public static class PinnedRuns
{
    #region Fields

    private static Dictionary<int, int>? ByPlayerId;

    #endregion

    #region Methods

    public static int? Of(int playerId) => Load().TryGetValue(playerId, out var encounterId) ? encounterId : null;

    public static bool IsPinned(int playerId, int encounterId) => Of(playerId) == encounterId;

    public static void Toggle(int playerId, int encounterId)
    {
        int? pinned = IsPinned(playerId, encounterId) ? null : encounterId;
        if (!RepositoryContext.EncounterRepository.SetPinnedRun(playerId, pinned))
        {
            return;
        }

        if (pinned is { } id)
        {
            Load()[playerId] = id;
        }
        else
        {
            Load().Remove(playerId);
        }
    }

    private static Dictionary<int, int> Load()
    {
        if (ByPlayerId != null)
        {
            return ByPlayerId;
        }

        ByPlayerId = RepositoryContext.EncounterRepository.GetPinnedRuns();
        return ByPlayerId;
    }

    #endregion
}
