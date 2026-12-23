using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public class PlayerHistoryService
{
    #region Get

    public static string GetPreviousNames(int player_id, string current_name)
    {
        var names = RepositoryContext.PlayerNameWorldHistoryRepository.GetHistoricalNames(player_id);
        var uniqueNames = names.Distinct()
                               .Where(n => !string.IsNullOrEmpty(n) && !string.Equals(n, current_name, StringComparison.OrdinalIgnoreCase))
                               .ToList();

        return string.Join(", ", uniqueNames);
    }

    public static string GetPreviousWorlds(int player_id, string current_world_name)
    {
        var worldIds = RepositoryContext.PlayerNameWorldHistoryRepository.GetHistoricalWorlds(player_id);
        var worldNames = worldIds.Where(w => w != 0)
                                 .Select(Sheets.GetWorldNameById)
                                 .Distinct()
                                 .Where(w => !string.IsNullOrEmpty(w) && !string.Equals(w, current_world_name, StringComparison.OrdinalIgnoreCase))
                                 .ToList();

        return string.Join(", ", worldNames);
    }

    public static List<PlayerNameWorldHistory> GetAllPlayerNameWorldHistories()
    {
        return RepositoryContext.PlayerNameWorldHistoryRepository.GetAllPlayerNameWorldHistories()?.ToList() ?? [];
    }

    #endregion

    #region Add

    public static void AddNameWorldHistory(int player_id, string player_name, uint world_id)
    {
        RepositoryContext.PlayerNameWorldHistoryRepository.CreatePlayerNameWorldHistory(new PlayerNameWorldHistory
        {
            PlayerId = player_id,
            PlayerName = player_name,
            WorldId = world_id,
        });
    }

    public static void AddCustomizeHistory(int player_id, byte[] player_customize)
    {
        RepositoryContext.PlayerCustomizeHistoryRepository.CreatePlayerCustomizeHistory(new PlayerCustomizeHistory
        {
            PlayerId = player_id,
            Customize = player_customize,
        });
    }

    #endregion

    #region Update

    public static void UpdatePlayerId(int original_player_id, int new_player_id)
    {
        RepositoryContext.PlayerNameWorldHistoryRepository.UpdatePlayerId(original_player_id, new_player_id);
        RepositoryContext.PlayerCustomizeHistoryRepository.UpdatePlayerId(original_player_id, new_player_id);
    }

    #endregion

    #region Delete

    public static void DeleteCustomizeHistory(int player_id) => RepositoryContext.PlayerCustomizeHistoryRepository.DeleteCustomizeHistory(player_id);

    public static void DeleteNameWorldHistory(int player_id) => RepositoryContext.PlayerNameWorldHistoryRepository.DeleteNameWorldHistory(player_id);

    #endregion
}
