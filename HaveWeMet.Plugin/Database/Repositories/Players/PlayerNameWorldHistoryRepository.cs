using System;
using System.Collections.Generic;
using System.Data;
using AutoMapper;
using Dapper;

namespace HaveWeMet;

public class PlayerNameWorldHistoryRepository : RepositoryBase
{
    #region Constructors

    public PlayerNameWorldHistoryRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Get

    public string[] GetHistoricalNames(int player_id)
    {
        const string sql = "SELECT player_name FROM player_name_world_histories WHERE player_id = @player_id ORDER BY updated DESC";
        return this.Read<string>(sql, new { player_id }, $"get historical names for PlayerID {player_id}").ToArray();
    }

    public uint[] GetHistoricalWorlds(int player_id)
    {
        const string sql = "SELECT world_id FROM player_name_world_histories WHERE player_id = @player_id ORDER BY updated DESC";
        return this.Read<uint>(sql, new { player_id }, $"get historical worlds for PlayerID {player_id}").ToArray();
    }

    public List<PlayerNameWorldHistory> GetAllPlayerNameWorldHistories()
    {
        return this.ReadAs<PlayerNameWorldHistoryDTO, PlayerNameWorldHistory>("SELECT * FROM player_name_world_histories", null, "get all player name world histories");
    }

    #endregion

    #region Add

    public int CreatePlayerNameWorldHistory(PlayerNameWorldHistory player_name_world_history)
    {
        const string sql = @"
        INSERT INTO player_name_world_histories (created, updated, is_migrated, player_name, world_id, player_id)
        VALUES (@created, @updated, @is_migrated, @player_name, @world_id, @player_id)
        RETURNING id";

        var historyDTO = this.Mapper.Map<PlayerNameWorldHistoryDTO>(player_name_world_history);
        SetCreateTimestamp(historyDTO);

        return this.Connection.ExecuteScalar<int>(sql, historyDTO);
    }

    #endregion

    #region Update

    public int UpdatePlayerId(int original_player_id, int new_player_id)
    {
        try
        {
            const string updateSql = "UPDATE player_name_world_histories SET player_id = @newPlayerId WHERE player_id = @originalPlayerId";

            return this.Connection.Execute(updateSql, new { newPlayerId = new_player_id, originalPlayerId = original_player_id });
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to update playerIds from {original_player_id} to {new_player_id}.");
            return 0;
        }
    }

    #endregion

    #region Delete

    public bool DeleteNameWorldHistory(int player_id)
    {
        const string sql = "DELETE FROM player_name_world_histories WHERE player_id = @player_id";
        return this.Run(sql, new { player_id }, $"delete the name history of player {player_id}");
    }

    #endregion
}
