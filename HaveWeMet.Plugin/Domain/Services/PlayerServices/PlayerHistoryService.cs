using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public class PlayerHistoryService
{
    #region Methods

    public static void UpdatePlayerId(int original_player_id, int new_player_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerHistoryService.UpdatePlayerId(): {original_player_id}, {new_player_id}");
        RepositoryContext.PlayerNameWorldHistoryRepository.UpdatePlayerId(original_player_id, new_player_id);
        RepositoryContext.PlayerCustomizeHistoryRepository.UpdatePlayerId(original_player_id, new_player_id);
    }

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

    public static void DeleteCustomizeHistory(int player_id)
    {
        RepositoryContext.PlayerCustomizeHistoryRepository.DeleteCustomizeHistory(player_id);
    }

    public static void DeleteNameWorldHistory(int player_id)
    {
        RepositoryContext.PlayerNameWorldHistoryRepository.DeleteNameWorldHistory(player_id);
    }

    public static string GetPreviousNames(int player_id, string current_name)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerHistoryService.GetPreviousNames(): {player_id}, {current_name}");
        var names = RepositoryContext.PlayerNameWorldHistoryRepository.GetHistoricalNames(player_id);
        if (names == null)
        {
            return string.Empty;
        }

        var uniqueNames = names
            .Distinct()
            .Where(n => !string.IsNullOrEmpty(n) &&
                        !string.Equals(n, current_name, StringComparison.OrdinalIgnoreCase))
            .ToList();

        return uniqueNames.Count != 0 ? string.Join(", ", uniqueNames) : string.Empty;
    }

    public static string GetPreviousWorlds(int player_id, string current_world_name)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerHistoryService.GetPreviousWorlds(): {player_id}, {current_world_name}");
        var worldIds = RepositoryContext.PlayerNameWorldHistoryRepository.GetHistoricalWorlds(player_id);
        if (worldIds == null)
        {
            return string.Empty;
        }

        var worldNames = worldIds
            .Where(w => w != 0)
            .Select(Sheets.GetWorldNameById)
            .Distinct()
            .Where(w => !string.IsNullOrEmpty(w) &&
                        !string.Equals(w, current_world_name, StringComparison.OrdinalIgnoreCase))
            .ToList();

        return worldNames.Count != 0 ? string.Join(", ", worldNames) : string.Empty;
    }

    public static List<PlayerNameWorldHistory> GetPlayerNameWorldHistory(int player_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerHistoryService.GetPlayerNameWorldHistory(): {player_id}");
        var nameWorldHistories = RepositoryContext.PlayerNameWorldHistoryRepository.GetPlayerNameWorldHistories(player_id);
        return nameWorldHistories == null ? [] : nameWorldHistories.ToList();
    }

    public static List<PlayerNameWorldHistory> GetAllPlayerNameWorldHistories()
    {
        Plugin.PluginLog.Verbose($"Entering PlayerHistoryService.GetAllPlayerNameWorldHistories()");
        var nameWorldHistories = RepositoryContext.PlayerNameWorldHistoryRepository.GetAllPlayerNameWorldHistories();
        return nameWorldHistories == null ? [] : nameWorldHistories.ToList();
    }

    public static List<PlayerCustomizeHistory> GetPlayerCustomizeHistory(int player_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerHistoryService.GetPlayerCustomizeHistory(): {player_id}");
        var customizeHistories = RepositoryContext.PlayerCustomizeHistoryRepository.GetPlayerCustomizeHistories(player_id);
        return customizeHistories == null ? [] : customizeHistories.ToList();
    }

    #endregion
}
