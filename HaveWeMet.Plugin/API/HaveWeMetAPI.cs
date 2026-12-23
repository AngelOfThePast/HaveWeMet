using System.Linq;
using System.Collections.Generic;

namespace HaveWeMet;

public class HaveWeMetAPI : IHaveWeMetAPI
{
    #region Properties

    public int APIVersion => 1;

    #endregion

    #region Get

    public string GetPlayerCurrentNameWorld(string player_name, uint world_id)
    {
        var foundPlayer = ServiceContext.PlayerDataService.GetPlayer(player_name, world_id);
        if (foundPlayer == null)
        {
            Plugin.PluginLog.Warning("Player not found");
            return $"{player_name} {world_id}";
        }

        return $"{foundPlayer.Name} {foundPlayer.WorldId}";
    }

    public string GetPlayerNotes(string player_name, uint world_id)
    {
        var foundPlayer = ServiceContext.PlayerDataService.GetPlayer(player_name, world_id);
        if (foundPlayer == null)
        {
            Plugin.PluginLog.Warning("Player not found");
            return string.Empty;
        }

        return foundPlayer.Notes;
    }

    public ((string, uint), (string, uint)[])[] GetAllPlayerNameWorldHistories()
    {
        var playersById = ServiceContext.PlayerDataService.GetAllPlayers().ToDictionary(p => p.Id);
        return PlayerHistoryService.GetAllPlayerNameWorldHistories()
                                   .GroupBy(h => h.PlayerId)
                                   .Where(g => playersById.ContainsKey(g.Key))
                                   .Select(g => (CurrentNameWorld(playersById[g.Key]), EarlierNameWorlds(g)))
                                   .ToArray();
    }

    private static (string, uint) CurrentNameWorld(Player player) => (player.Name, player.WorldId);

    private static (string, uint)[] EarlierNameWorlds(IEnumerable<PlayerNameWorldHistory> player_histories)
    {
        return player_histories.Select(h => (h.PlayerName, h.WorldId))
                               .ToArray();
    }

    #endregion
}
