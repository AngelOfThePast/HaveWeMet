using System;
using System.Linq;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;

namespace HaveWeMet;

/// <inheritdoc cref="IHaveWeMetAPI" />
[SuppressMessage("Performance", "CA1854:Prefer the \'IDictionary.TryGetValue(TKey, out TValue)\' method")]
public class HaveWeMetAPI : IHaveWeMetAPI
{
    #region Fields

    private readonly bool Initialized;

    #endregion

    #region Properties

    /// <inheritdoc />
    public int APIVersion => 1;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="HaveWeMetAPI"/> class.
    /// </summary>
    public HaveWeMetAPI()
    {
        this.Initialized = true;
    }

    #endregion

    #region Methods

    /// <inheritdoc />
    public string GetPlayerCurrentNameWorld(string name, uint world_id)
    {
        Plugin.PluginLog.Verbose($"Entering HaveWeMetAPI.GetPlayerCurrentNameWorld({name}, {world_id})");
        this.CheckInitialized();

        var player = ServiceContext.PlayerDataService.GetPlayer(name, world_id);
        if (player == null)
        {
            Plugin.PluginLog.Warning("Player not found");
            return $"{name} {world_id}";
        }

        return $"{player.Name} {player.WorldId}";
    }

    /// <inheritdoc />
    public string GetPlayerNotes(string name, uint world_id)
    {
        Plugin.PluginLog.Verbose($"Entering HaveWeMetAPI.GetPlayerNotes({name}, {world_id})");
        this.CheckInitialized();
        var player = ServiceContext.PlayerDataService.GetPlayer(name, world_id);
        if (player == null)
        {
            Plugin.PluginLog.Warning("Player not found");
            return string.Empty;
        }

        return player.Notes;
    }

    /// <inheritdoc />
    public ((string, uint), (string, uint)[])[] GetAllPlayerNameWorldHistories()
    {
        Plugin.PluginLog.Verbose($"Entering HaveWeMetAPI.GetAllPlayerNameWorldHistories()");
        this.CheckInitialized();

        var playerHistories = PlayerChangeService.GetAllPlayerNameWorldHistories();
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
        foreach(var result in combinedResults)
        {
            var player = playerObjList.FirstOrDefault(p => p.Id == result.Key);
            if(player != null)
            {
                toReturn.Add(((player.Name, player.WorldId), result.Value.ToArray()));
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

        const string msg = "API is not initialized.";
        Plugin.PluginLog.Warning(msg);
        throw new InvalidOperationException(msg);
    }

    #endregion
}
