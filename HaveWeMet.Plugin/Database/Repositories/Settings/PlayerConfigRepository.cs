using System;
using System.Collections.Generic;
using System.Data;
using AutoMapper;
using Dapper;

namespace HaveWeMet;

public class PlayerConfigRepository : RepositoryBase
{
    #region Constructors

    public PlayerConfigRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Get

    public int? GetIdByPlayerId(int player_id)
    {
        const string sql = "SELECT id FROM player_config WHERE player_id = @player_id";
        return this.ReadFirst<int?>(sql, new { player_id }, $"get player config id by player id {player_id}");
    }

    public PlayerConfig? GetPlayerConfigByGroupId(int group_id)
    {
        try
        {
            const string sql = "SELECT * FROM player_config WHERE category_id = @category_id";
            var configDTO = this.Connection.QuerySingleOrDefault<PlayerConfigDTO>(sql, new { category_id = group_id });

            return this.Mapper.Map<PlayerConfig>(configDTO);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to get player config by group id {group_id}.");
            return null;
        }
    }

    public PlayerConfig? GetDefaultPlayerConfig()
    {
        try
        {
            const string sql = "SELECT * FROM player_config WHERE player_id IS NULL AND category_id IS NULL;";
            var configDTO = this.Connection.QuerySingleOrDefault<PlayerConfigDTO>(sql);

            return this.Mapper.Map<PlayerConfig>(configDTO);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to get default player config.");
            return null;
        }
    }

    #endregion

    #region Add

    public int CreatePlayerConfig(PlayerConfig config)
    {
        var configDTO = this.Mapper.Map<PlayerConfigDTO>(config);
        SetCreateTimestamp(configDTO);

        const string insertSql = @"
            INSERT INTO player_config
            (
                player_config_type,
                player_list_name_color,
                player_list_icons,
                updated,
                created,
                player_id,
                category_id
            )
            VALUES
            (
                @player_config_type,
                @player_list_name_color,
                @player_list_icons,
                @updated,
                @created,
                @player_id,
                @category_id
            )
            RETURNING id";

        return this.Insert(insertSql, configDTO, "create player config");
    }

    #endregion

    #region Update

    public void UpdatePlayerConfig(PlayerConfig config)
    {
        var configDTO = this.Mapper.Map<PlayerConfigDTO>(config);
        SetUpdateTimestamp(configDTO);
        const string sql = @"
        UPDATE player_config
        SET
            player_config_type = @player_config_type,
            player_list_name_color = @player_list_name_color,
            player_list_icons = @player_list_icons,
            updated = @updated,
            player_id = @player_id,
            category_id = @category_id
        WHERE id = @id";
        this.Run(sql, configDTO, "update player config");
    }

    #endregion

    #region Delete

    public void DeletePlayerConfigByGroupId(int group_id)
    {
        const string sql = "DELETE FROM player_config WHERE category_id = @category_id";
        this.Run(sql, new { category_id = group_id }, $"delete player config by group id {group_id}");
    }

    public void DeletePlayerConfigByPlayerId(int player_id)
    {
        const string sql = "DELETE FROM player_config WHERE player_id = @playerId";
        this.Run(sql, new { playerId = player_id }, $"delete player config by player id {player_id}");
    }

    public void DeletePlayerConfigs(List<int> config_ids)
    {
        try
        {
            const string sql = "DELETE FROM player_config WHERE id IN @configIds";
            this.Connection.Execute(sql, new { configIds = config_ids });
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to delete player configs for player config ids {string.Join(", ", config_ids)}.");
        }
    }

    #endregion
}
