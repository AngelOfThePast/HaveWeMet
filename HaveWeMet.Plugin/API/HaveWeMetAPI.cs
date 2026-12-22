using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace HaveWeMet;

[SuppressMessage("Performance", "CA1854:Prefer the \'IDictionary.TryGetValue(TKey, out TValue)\' method")]
public class HaveWeMetAPI : IHaveWeMetAPI
{
    #region Fields

    private readonly bool Initialized;

    #endregion

    #region Properties

    public int APIVersion => 1;

    #endregion

    #region Constructors

    public HaveWeMetAPI()
    {
        this.Initialized = true;
    }

    #endregion

    #region Methods

    public string GetPlayerCurrentNameWorld(string player_name, uint world_id)
    {
        Plugin.PluginLog.Verbose($"Entering HaveWeMetAPI.GetPlayerCurrentNameWorld({player_name}, {world_id})");
        this.CheckInitialized();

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
        Plugin.PluginLog.Verbose($"Entering HaveWeMetAPI.GetPlayerNotes({player_name}, {world_id})");
        this.CheckInitialized();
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
        Plugin.PluginLog.Verbose($"Entering HaveWeMetAPI.GetAllPlayerNameWorldHistories()");
        this.CheckInitialized();

        var playerHistories = PlayerHistoryService.GetAllPlayerNameWorldHistories();
        if (playerHistories == null)
        {
            Plugin.PluginLog.Warning("No player name/world history found.");
            return [];
        }

        Dictionary<int, List<(string, uint)>> combinedResults = [];
        foreach(var playerHistory in playerHistories)
        {
            if (!combinedResults.ContainsKey(playerHistory.PlayerId))
            {
                combinedResults.Add(playerHistory.PlayerId, []);
            }

            combinedResults[playerHistory.PlayerId].Add((playerHistory.PlayerName, playerHistory.WorldId));
        }

        var playerObjList = ServiceContext.PlayerDataService.GetAllPlayers().Where(x => combinedResults.ContainsKey(x.Id))
                                                                            .ToList();
        List<((string, uint), (string, uint)[])> toReturn = [];
        foreach(var playersHistory in combinedResults)
        {
            var playerWithHistory = playerObjList.FirstOrDefault(p => p.Id == playersHistory.Key);
            if(playerWithHistory != null)
            {
                toReturn.Add(((playerWithHistory.Name, playerWithHistory.WorldId), playersHistory.Value.ToArray()));
            }
        }

        return [.. toReturn];
    }

    private void CheckInitialized()
    {
        Plugin.PluginLog.Verbose("Entering HaveWeMetAPI.CheckInitialized()");
        if (this.Initialized)
        {
            return;
        }

        const string notReadyMessage = "API is not initialized.";
        Plugin.PluginLog.Warning(notReadyMessage);
        throw new InvalidOperationException(notReadyMessage);
    }

    #endregion
}
