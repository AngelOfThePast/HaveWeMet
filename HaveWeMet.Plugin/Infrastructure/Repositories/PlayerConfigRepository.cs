using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;
using Newtonsoft.Json;
using Dapper;
using FluentDapperLite.Repository;

namespace HaveWeMet;

public class PlayerConfigRepository : BaseRepository
{
    #region Constructors

    public PlayerConfigRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Methods

    public int? GetIdByPlayerId(int player_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigRepository.GetIdByPlayerId(): {player_id}");
        try
        {
            const string sql = "SELECT id FROM player_config WHERE player_id = @player_id";
            var id = this.Connection.QueryFirstOrDefault<int?>(sql, new { player_id = player_id });

            return id;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to get player config id by player id {player_id}.");
            return null;
        }
    }

    public int CreatePlayerConfig(PlayerConfig config)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigRepository.CreatePlayerConfig(): {config.PlayerConfigType}");
        try
        {
            var configDTO = this.Mapper.Map<PlayerConfigDTO>(config);
            SetCreateTimestamp(configDTO);

            const string insertSql = @"
                INSERT INTO player_config
                (
                    player_config_type,
                    player_list_name_color,
                    player_list_icons,
                    nameplate_custom_title,
                    nameplate_show_in_overworld,
                    nameplate_show_in_content,
                    nameplate_show_in_high_end_content,
                    nameplate_color,
                    nameplate_use_color,
                    nameplate_use_color_if_dead,
                    nameplate_title_type,
                    alert_name_change,
                    alert_world_transfer,
                    alert_proximity,
                    alert_format_include_category,
                    alert_format_include_custom_title,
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
                    @nameplate_custom_title,
                    @nameplate_show_in_overworld,
                    @nameplate_show_in_content,
                    @nameplate_show_in_high_end_content,
                    @nameplate_color,
                    @nameplate_use_color,
                    @nameplate_use_color_if_dead,
                    @nameplate_title_type,
                    @alert_name_change,
                    @alert_world_transfer,
                    @alert_proximity,
                    @alert_format_include_category,
                    @alert_format_include_custom_title,
                    @updated,
                    @created,
                    @player_id,
                    @category_id
                )
                RETURNING id";

            var newId = this.Connection.ExecuteScalar<int>(insertSql, configDTO);

            return newId;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to create player config.", config);
            return 0;
        }
    }

    public void UpdatePlayerConfig(PlayerConfig config)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigRepository.UpdatePlayerConfig(): {config.PlayerConfigType}");
        try
        {
            var configDTO = this.Mapper.Map<PlayerConfigDTO>(config);
            SetUpdateTimestamp(configDTO);
            const string sql = @"
            UPDATE player_config
            SET
                player_config_type = @player_config_type,
                player_list_name_color = @player_list_name_color,
                player_list_icons = @player_list_icons,
                nameplate_custom_title = @nameplate_custom_title,
                nameplate_show_in_overworld = @nameplate_show_in_overworld,
                nameplate_show_in_content = @nameplate_show_in_content,
                nameplate_show_in_high_end_content = @nameplate_show_in_high_end_content,
                nameplate_color = @nameplate_color,
                nameplate_use_color = @nameplate_use_color,
                nameplate_use_color_if_dead = @nameplate_use_color_if_dead,
                nameplate_title_type = @nameplate_title_type,
                alert_name_change = @alert_name_change,
                alert_world_transfer = @alert_world_transfer,
                alert_proximity = @alert_proximity,
                alert_format_include_category = @alert_format_include_category,
                alert_format_include_custom_title = @alert_format_include_custom_title,
                updated = @updated,
                player_id = @player_id,
                category_id = @category_id
            WHERE id = @id";
            this.Connection.Execute(sql, configDTO);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to update player config.", config);
        }
    }

    public PlayerConfig? GetPlayerConfigByCategoryId(int category_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigRepository.GetPlayerConfigByCategoryId(): {category_id}");
        try
        {
            const string sql = "SELECT * FROM player_config WHERE category_id = @category_id";
            var configDTO = this.Connection.QuerySingleOrDefault<PlayerConfigDTO>(sql, new { category_id = category_id });

            return this.Mapper.Map<PlayerConfig>(configDTO);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to get player config by category id {category_id}.");
            return null;
        }
    }

    public void DeletePlayerConfigByCategoryId(int category_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigRepository.DeletePlayerConfigByCategoryId(): {category_id}");
        try
        {
            const string sql = "DELETE FROM player_config WHERE category_id = @category_id";
            this.Connection.Execute(sql, new { category_id = category_id });
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to delete player config by category id {category_id}.");
        }
    }

    public PlayerConfig? GetDefaultPlayerConfig()
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigRepository.GetDefaultPlayerConfig()");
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

    public void DeletePlayerConfigByPlayerId(int player_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigRepository.DeletePlayerConfigByPlayerId(): {player_id}");
        try
        {
            const string sql = "DELETE FROM player_config WHERE player_id = @playerId";
            this.Connection.Execute(sql, new { playerId = player_id });
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to delete player config by player id {player_id}.");
        }
    }

    public void DeletePlayerConfigs(List<int> config_ids)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigRepository.DeletePlayerConfigs(): {string.Join(", ", config_ids)}");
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

    public bool CreatePlayerConfigs(List<PlayerConfig> player_configs)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigRepository.CreatePlayerConfigs(): {player_configs.Count}");
        var uniqueCategoryIds = new HashSet<int?>();
        foreach (var config in player_configs)
        {
            if (config.CategoryId.HasValue &&
                !uniqueCategoryIds.Add(config.CategoryId.Value))
            {
                Plugin.PluginLog.Error($"Duplicate CategoryId: {config.CategoryId.Value}");
                return false;
            }
        }

        using var transaction = this.Connection.BeginTransaction();
        try
        {
            const string insertSql = @"
                INSERT INTO player_config
                (
                    player_config_type,
                    player_list_name_color,
                    player_list_icons,
                    nameplate_custom_title,
                    nameplate_show_in_overworld,
                    nameplate_show_in_content,
                    nameplate_show_in_high_end_content,
                    nameplate_color,
                    nameplate_use_color,
                    nameplate_use_color_if_dead,
                    nameplate_title_type,
                    alert_name_change,
                    alert_world_transfer,
                    alert_proximity,
                    alert_format_include_category,
                    alert_format_include_custom_title,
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
                    @nameplate_custom_title,
                    @nameplate_show_in_overworld,
                    @nameplate_show_in_content,
                    @nameplate_show_in_high_end_content,
                    @nameplate_color,
                    @nameplate_use_color,
                    @nameplate_use_color_if_dead,
                    @nameplate_title_type,
                    @alert_name_change,
                    @alert_world_transfer,
                    @alert_proximity,
                    @alert_format_include_category,
                    @alert_format_include_custom_title,
                    @updated,
                    @created,
                    @player_id,
                    @category_id
                )";

            var playerConfigDTOs = player_configs.Select(c => this.Mapper.Map<PlayerConfigDTO>(c))
                                                 .ToList();
            foreach (var configDTO in playerConfigDTOs)
            {
                SetCreateTimestamp(configDTO);
            }

            this.Connection.Execute(insertSql, playerConfigDTOs, transaction);
            transaction.Commit();

            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to create player configs.");
            transaction.Rollback();

            return false;
        }
    }

    #endregion
}
