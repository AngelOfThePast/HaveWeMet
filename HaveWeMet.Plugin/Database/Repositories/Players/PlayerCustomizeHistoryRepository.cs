using System;
using System.Data;
using AutoMapper;
using Dapper;

namespace HaveWeMet;

public class PlayerCustomizeHistoryRepository : RepositoryBase
{
    #region Constructors

    public PlayerCustomizeHistoryRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Add

    public bool CreatePlayerCustomizeHistory(PlayerCustomizeHistory player_customize_history)
    {
        var historyDTO = this.Mapper.Map<PlayerCustomizeHistoryDTO>(player_customize_history);
        SetCreateTimestamp(historyDTO);
        const string sql = @"
                INSERT INTO player_customize_histories (is_migrated, player_id, customize, created, updated)
                VALUES (@is_migrated, @player_id, @customize, @created, @updated)";
        return this.Run(sql, historyDTO, "create player customize history");
    }

    #endregion

    #region Update

    public int UpdatePlayerId(int oldest_player_id, int new_player_id)
    {
        try
        {
            const string updateSql = "UPDATE player_customize_histories SET player_id = @newPlayerId WHERE player_id = @oldestPlayerId";

            return this.Connection.Execute(updateSql, new { newPlayerId = new_player_id, oldestPlayerId = oldest_player_id });
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to update playerIds from {oldest_player_id} to {new_player_id}.");
            return 0;
        }
    }

    #endregion

    #region Delete

    public void DeleteCustomizeHistory(int player_id)
    {
        const string sql = "DELETE FROM player_customize_histories WHERE player_id = @player_id";
        this.Run(sql, new { player_id }, $"delete customize history for player id {player_id}");
    }

    #endregion
}
