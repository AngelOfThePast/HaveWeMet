using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;
using Dapper;
using FluentDapperLite.Repository;

namespace HaveWeMet;

public class PlayerNameWorldHistoryRepository : BaseRepository
{
    #region Constructors

    public PlayerNameWorldHistoryRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Methods

    public int CreatePlayerNameWorldHistory(PlayerNameWorldHistory player_name_world_history)
    {
        const string sql = @"
        INSERT INTO player_name_world_histories (created, updated, is_migrated, player_name, world_id, player_id)
        VALUES (@created, @updated, @is_migrated, @player_name, @world_id, @player_id)
        RETURNING id";

        var historyDto = this.Mapper.Map<PlayerNameWorldHistoryDTO>(player_name_world_history);
        SetCreateTimestamp(historyDto);

        var newId = this.Connection.ExecuteScalar<int>(sql, historyDto);
        return newId;
    }

    public int UpdatePlayerId(int original_player_id, int new_player_id)
    {
        Plugin.PluginLog.Verbose("Entering PlayerNameWorldHistoryRepository.UpdatePlayerId()");
        try
        {
            const string updateSql = "UPDATE player_name_world_histories SET player_id = @newPlayerId WHERE player_id = @originalPlayerId";

            var numberOfUpdatedRecords = this.Connection.Execute(updateSql, new { newPlayerId = new_player_id, originalPlayerId = original_player_id });
            return numberOfUpdatedRecords;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to update playerIds from {original_player_id} to {new_player_id}.");
            return 0;
        }
    }

    public string[]? GetHistoricalNames(int player_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerNameWorldHistoryRepository.GetHistoricalNames(): {player_id}");
        try
        {
            const string sql = "SELECT player_name FROM player_name_world_histories WHERE player_id = @player_id ORDER BY updated DESC";
            return this.Connection.Query<string>(sql, new { player_id = player_id }).ToArray();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to get historical names for PlayerID {player_id}.");
            return null;
        }
    }

    public IEnumerable<uint>? GetHistoricalWorlds(int player_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerNameWorldHistoryRepository.GetHistoricalWorlds(): {player_id}");
        try
        {
            const string sql = "SELECT world_id FROM player_name_world_histories WHERE player_id = @player_id ORDER BY updated DESC";
            return this.Connection.Query<uint>(sql, new { player_id = player_id }).ToArray();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to get historical worlds for PlayerID {player_id}.");
            return null;
        }
    }

    public IEnumerable<PlayerNameWorldHistory> GetPlayerNameWorldHistories(int player_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerNameWorldHistoryRepository.GetPlayerNameWorldHistories(): {player_id}");
        try
        {
            const string sql = "SELECT * FROM player_name_world_histories WHERE player_id = @player_id ORDER BY updated DESC";
            return this.Connection.Query<PlayerNameWorldHistoryDTO>(sql, new { player_id = player_id }).Select(x => this.Mapper.Map<PlayerNameWorldHistory>(x));
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to get player name world history for PlayerID {player_id}");
            return new List<PlayerNameWorldHistory>();
        }
    }

    public IEnumerable<PlayerNameWorldHistory>? GetPlayerNameWorldHistories(int[] player_ids)
    {
        const int maxPerQuery = 750;
        Plugin.PluginLog.Verbose($"Entering PlayerNameWorldHistoryRepository.GetPlayerNameWorldHistories()");
        try
        {
            List<PlayerNameWorldHistory> results = new();
            string sqlBase = "SELECT * FROM player_name_world_histories ";
            for (int pageStart = 0; pageStart < player_ids.Length; pageStart += maxPerQuery)
            {
                string whereClause = $"WHERE player_id = {player_ids[pageStart]}";
                for (int i = pageStart + 1; i < pageStart + maxPerQuery &&
                                            i < player_ids.Length; i++)
                {
                    whereClause += $" OR player_id = {player_ids[i]}";
                }
                string sql = sqlBase + whereClause;
                var pageResults = this.Connection.Query<PlayerNameWorldHistoryDTO>(sql).Select(x => this.Mapper.Map<PlayerNameWorldHistory>(x));
                results = results.Concat(pageResults)
                                 .ToList();
            }
            return results;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to get bulk player name world history");
            return null;
        }
    }

    public IEnumerable<PlayerNameWorldHistory>? GetAllPlayerNameWorldHistories() {
        Plugin.PluginLog.Verbose($"Entering PlayerNameWorldHistoryRepository.GetPlayerNameWorldHistories()");
        try {
            const string sql = "SELECT * from player_name_world_histories";
            return this.Connection.Query<PlayerNameWorldHistoryDTO>(sql).Select(x => this.Mapper.Map<PlayerNameWorldHistory>(x));
        }
        catch (Exception ex) {
            Plugin.PluginLog.Error(ex, $"Failed to get all player name world histories");
            return null;
        }
    }

    public bool DeleteNameWorldHistory(int player_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerNameWorldHistoryRepository.DeleteNameWorldHistory(): {player_id}");
        try
        {
            const string sql = "DELETE FROM player_name_world_histories WHERE player_id = @player_id";
            this.Connection.Execute(sql, new { player_id = player_id });
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to delete NameWorldHistory for PlayerID {player_id}");
            return false;
        }
    }

    public bool CreatePlayerNameWorldHistories(IEnumerable<PlayerNameWorldHistory> player_name_world_histories_list)
    {
        Plugin.PluginLog.Verbose("Entering PlayerNameWorldHistoryRepository.CreatePlayerNameWorldHistories()");
        using var transaction = this.Connection.BeginTransaction();
        try
        {
            const string sql = @"
        INSERT INTO player_name_world_histories (created, updated, is_migrated, player_name, world_id, player_id)
        VALUES (@created, @updated, @is_migrated, @player_name, @world_id, @player_id)";

            var historyDTOs = player_name_world_histories_list.Select(h => new PlayerNameWorldHistoryDTO
            {
                player_id = h.PlayerId,
                player_name = h.PlayerName,
                world_id = h.WorldId,
                is_migrated = h.IsMigrated,
                created = h.Created,
                updated = h.Updated,
            })
                                                              .ToList();

            this.Connection.Execute(sql, historyDTOs, transaction);

            transaction.Commit();
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to create PlayerNameWorldHistories.");
            transaction.Rollback();
            return false;
        }
    }

    #endregion
}
