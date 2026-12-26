using System.Collections.Generic;

namespace HaveWeMet;

public static class PinnedRuns
{
    #region Properties

    private static Dictionary<int, int>? ByPlayerId { get; set; }

    #endregion

    #region Get

    public static bool IsPinned(int player_id, int encounter_id) => Of(player_id) == encounter_id;

    public static int? Of(int player_id) => Load().TryGetValue(player_id, out var encounterId) ? encounterId : null;

    #endregion

    #region Update

    public static void Toggle(int player_id, int encounter_id)
    {
        var isPinned = IsPinned(player_id, encounter_id);
        if (!RepositoryContext.EncounterRepository.SetPinnedRun(player_id, isPinned ? null : encounter_id))
        {
            return;
        }

        if (isPinned)
        {
            Load().Remove(player_id);
        }
        else
        {
            Load()[player_id] = encounter_id;
        }
    }

    public static void Forget() => ByPlayerId = null;

    #endregion

    #region Helpers

    private static Dictionary<int, int> Load() => ByPlayerId ??= RepositoryContext.EncounterRepository.GetPinnedRuns();

    #endregion
}
