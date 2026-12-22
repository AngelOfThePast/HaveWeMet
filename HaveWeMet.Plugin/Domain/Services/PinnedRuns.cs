using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class PinnedRuns
{
    #region Fields

    private static Dictionary<int, int>? ByPlayerId;

    #endregion

    #region Methods

    public static int? Of(int player_id)
    {
        return Load().TryGetValue(player_id, out var encounterId) ? encounterId : null;
    }

    public static bool IsPinned(int player_id, int encounter_id)
    {
        return Of(player_id) == encounter_id;
    }

    public static void Toggle(int player_id, int encounter_id)
    {
        int? pinned = IsPinned(player_id, encounter_id) ? null : encounter_id;
        if (!RepositoryContext.EncounterRepository.SetPinnedRun(player_id, pinned))
        {
            return;
        }

        if (pinned is { } pinnedRunId)
        {
            Load()[player_id] = pinnedRunId;
        }
        else
        {
            Load().Remove(player_id);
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
