using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;

using Dapper;
using FluentDapperLite.Repository;

namespace HaveWeMet;

public class PlayerCustomizeHistoryRepository : BaseRepository
{
    #region Constructors

    public PlayerCustomizeHistoryRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Methods

    public int UpdatePlayerId(int oldest_player_id, int new_player_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerCustomizeHistoryRepository.UpdatePlayerId(): {oldest_player_id}, {new_player_id}.");
        try
        {
            const string updateSql = "UPDATE player_customize_histories SET player_id = @newPlayerId WHERE player_id = @oldestPlayerId";

            var numberOfUpdatedRecords = this.Connection.Execute(updateSql, new { newPlayerId = new_player_id, oldestPlayerId = oldest_player_id });
            return numberOfUpdatedRecords;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to update playerIds from {oldest_player_id} to {new_player_id}.");
            return 0;
        }
    }

    public bool CreatePlayerCustomizeHistory(PlayerCustomizeHistory player_customize_history)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerCustomizeHistoryRepository.CreatePlayerCustomizeHistory(): {player_customize_history}.");
        try
        {
            var historyDto = this.Mapper.Map<PlayerCustomizeHistoryDTO>(player_customize_history);
            SetCreateTimestamp(historyDto);
            const string sql = @"
                    INSERT INTO player_customize_histories (is_migrated, player_id, customize, created, updated)
                    VALUES (@is_migrated, @player_id, @customize, @created, @updated)";
            this.Connection.Execute(sql, historyDto);
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to create player customize history.", player_customize_history);
            return false;
        }
    }

    public void DeleteCustomizeHistory(int player_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerCustomizeHistoryRepository.DeleteCustomizeHistory(): {player_id}.");
        try
        {
            const string sql = "DELETE FROM player_customize_histories WHERE player_id = @player_id";
            this.Connection.Execute(sql, new { player_id = player_id });
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to delete customize history for player id {player_id}.");
        }
    }

    public bool CreatePlayerCustomizeHistories(List<PlayerCustomizeHistory> player_customize_histories)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerCustomizeHistoryRepository.CreatePlayerCustomizeHistories(): {player_customize_histories}.");
        using var transaction = this.Connection.BeginTransaction();
        try
        {
            const string sql = @"
                INSERT INTO player_customize_histories (player_id, customize, is_migrated, created, updated)
                VALUES (@player_id, @customize, @is_migrated, @created, @updated)";

            var playerCustomizeHistoryDTOs = player_customize_histories.Select(h => new PlayerCustomizeHistoryDTO
            {
                player_id = h.PlayerId,
                customize = h.Customize,
                is_migrated = h.IsMigrated,
                created = h.Created,
                updated = h.Updated,
            })
                                                                       .ToList();

            this.Connection.Execute(sql, playerCustomizeHistoryDTOs, transaction);
            transaction.Commit();
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to create player customize histories.");
            transaction.Rollback();
            return false;
        }
    }

    public List<PlayerCustomizeHistory> GetPlayerCustomizeHistories(int player_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerCustomizeHistoryRepository.GetPlayerCustomizeHistories(): {player_id}.");
        try
        {
            const string sql = "SELECT * FROM player_customize_histories WHERE player_id = @player_id";
            var playerCustomizeHistories = this.Connection.Query<PlayerCustomizeHistoryDTO>(sql, new { player_id = player_id });
            return playerCustomizeHistories.Select(h => this.Mapper.Map<PlayerCustomizeHistory>(h))
                                           .ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to get player customize histories for player id {player_id}.");
            return new List<PlayerCustomizeHistory>();
        }
    }

    #endregion
}
