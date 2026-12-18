using System;
using System.Collections.Generic;
using System.Data;
using System.Data.SQLite;
using System.Linq;
using AutoMapper;

using Dapper;
using FluentDapperLite.Repository;

namespace HaveWeMet;

public class PlayerRepository : BaseRepository
{
    #region Constructors

    public PlayerRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Methods

    public IEnumerable<Player> GetAllPlayersWithRelations()
    {
        Plugin.PluginLog.Verbose("Entering PlayerRepository.GetAllPlayersWithRelations()");
        var players = new Dictionary<int, Player>();

        try
        {
            const string playerSql = "SELECT * FROM players";
            var playerDTOs = this.Connection.Query<PlayerDTO>(playerSql);
            foreach (var dto in playerDTOs)
            {
                var player = this.Mapper.Map<Player>(dto);
                player.AssignedTags = new List<Tag>();
                player.AssignedCategories = new List<Category>();
                player.PlayerConfig = new PlayerConfig(PlayerConfigType.Player)
                {
                    PlayerId = player.Id,
                };
                players.Add(player.Id, player);
            }

            var tagDict = this.Connection.Query<TagDTO>("SELECT * FROM tags")
                                         .ToDictionary<TagDTO, int, Tag>(t => t.id, t => this.Mapper.Map<Tag>(t));

            var categoryDict = this.Connection.Query<CategoryDTO>("SELECT * FROM categories")
                                              .ToDictionary<CategoryDTO, int, Category>(c => c.id, c => this.Mapper.Map<Category>(c));

            const string tagSql = "SELECT * FROM player_tags";
            var playerTagDTOs = this.Connection.Query<PlayerTagDTO>(tagSql);
            foreach (var dto in playerTagDTOs)
            {
                if (players.TryGetValue(dto.player_id, out var player))
                {
                    player.AssignedTags.Add(tagDict[dto.tag_id]);
                    if (dto.visibility != (int)TagVisibility.Inherit)
                    {
                        player.TagVisibilities[dto.tag_id] = (TagVisibility)dto.visibility;
                    }
                }
            }

            const string categoryConfigSql = "SELECT * FROM player_config WHERE category_id IS NOT NULL";
            var categoryConfigDTOs = this.Connection.Query<PlayerConfigDTO>(categoryConfigSql);
            var categoryConfigDict = categoryConfigDTOs
                .Where(dto => dto.category_id.HasValue)
                .ToDictionary(
                    dto => dto.category_id!.Value,
                    dto => this.Mapper.Map<PlayerConfig>(dto));

            const string categorySql = "SELECT player_id, category_id, source_type, source_id FROM player_group_sources";
            var groupSourceDTOs = this.Connection.Query<PlayerGroupSourceDTO>(categorySql);
            foreach (var dto in groupSourceDTOs)
            {
                if (players.TryGetValue(dto.player_id, out var player))
                {
                    player.GroupLinks.Add(new GroupAssignment(dto.category_id, new GroupSource((GroupSourceType)dto.source_type, dto.source_id)));
                    if (player.AssignedCategories.Any(assigned => assigned.Id == dto.category_id))
                    {
                        continue;
                    }

                    var category = categoryDict[dto.category_id];
                    if (categoryConfigDict.TryGetValue(category.Id, out var config))
                    {
                        category.PlayerConfig = config;
                    }

                    player.AssignedCategories.Add(category);
                }
            }

            const string configSql = "SELECT * FROM player_config";
            var playerConfigDTOs = this.Connection.Query<PlayerConfigDTO>(configSql);
            foreach (var dto in playerConfigDTOs)
            {
                if (dto.player_id is null or 0)
                {
                    continue;
                }

                if (players.TryGetValue((int)dto.player_id, out var player))
                {
                    var config = this.Mapper.Map<PlayerConfig>(dto);
                    player.PlayerConfig = config;
                }
            }
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to fetch all players with relations.");
            return Enumerable.Empty<Player>();
        }

        return players.Values;
    }

    public bool UpdatePlayer(Player player)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerRepository.UpdatePlayer(): {player.Id}");
        try
        {
            var playerDto = this.Mapper.Map<PlayerDTO>(player);
            SetUpdateTimestamp(playerDto);
            const string sql = @"
        UPDATE players
        SET
            key = @key,
            last_alert_sent = @last_alert_sent,
            first_seen = @first_seen,
            last_seen = @last_seen,
            customize = @customize,
            seen_count = @seen_count,
            overworld_seen_count = @overworld_seen_count,
            free_company_state = @free_company_state,
            free_company_tag = @free_company_tag,
            name = @name,
            notes = @notes,
            world_id = @world_id,
            last_territory_type = @last_territory_type,
            updated = @updated,
            content_id = @content_id,
            entity_id = @entity_id
        WHERE id = @id";
            this.Connection.Execute(sql, playerDto);
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to update player with PlayerID {player.Id} ({player.Key}).");
            return false;
        }
    }

    public bool DeletePlayer(int player_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerRepository.DeletePlayer(): {player_id}");
        try
        {
            const string sql = @"DELETE FROM players WHERE id = @player_id";
            this.Connection.Execute(sql, new { player_id = player_id });
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to delete player with PlayerID {player_id}.");
            return false;
        }
    }

    public List<int> GetUnprotectedPlayers(List<int> player_ids)
    {
        const string sql = @"SELECT p.id FROM players p
            WHERE p.id IN @player_ids
              AND COALESCE(p.notes, '') = ''
              AND NOT EXISTS (SELECT 1 FROM player_tags t JOIN tags tg ON tg.id = t.tag_id WHERE t.player_id = p.id AND tg.type = @custom_tag)
              AND NOT EXISTS (SELECT 1 FROM player_config c WHERE c.player_id = p.id)
              AND NOT EXISTS (SELECT 1 FROM player_group_sources g WHERE g.player_id = p.id AND g.source_type <> @location_default)";
        return player_ids
            .Chunk(500)
            .SelectMany(c => this.Connection.Query<int>(sql, new { player_ids = c, custom_tag = (int)TagType.Custom, location_default = (int)GroupSourceType.LocationDefault }))
            .ToList();
    }

    public bool DeletePlayersWithRelations(List<int> player_ids)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerRepository.DeletePlayersWithRelations(): {string.Join(", ", player_ids)}");
        using var transaction = this.Connection.BeginTransaction();
        try
        {
            const string sqlFormat = "DELETE FROM {0} WHERE player_id IN @player_ids";

            this.Connection.Execute(string.Format(sqlFormat, "player_customize_histories"), new { player_ids = player_ids }, transaction);
            this.Connection.Execute(string.Format(sqlFormat, "player_name_world_histories"), new { player_ids = player_ids }, transaction);
            this.Connection.Execute(string.Format(sqlFormat, "player_group_sources"), new { player_ids = player_ids }, transaction);
            this.Connection.Execute(string.Format(sqlFormat, "player_config"), new { player_ids = player_ids }, transaction);
            this.Connection.Execute(string.Format(sqlFormat, "player_tags"), new { player_ids = player_ids }, transaction);
            this.Connection.Execute(string.Format(sqlFormat, "encounter_event_players"), new { player_ids = player_ids }, transaction);
            this.Connection.Execute(string.Format(sqlFormat, "player_encounters"), new { player_ids = player_ids }, transaction);

            const string deletePlayersSql = "DELETE FROM players WHERE id IN @player_ids";
            this.Connection.Execute(deletePlayersSql, new { player_ids = player_ids }, transaction);

            transaction.Commit();
            return true;
        }
        catch (Exception ex)
        {
            transaction.Rollback();
            Plugin.PluginLog.Error(ex, $"Failed to delete players and their relations for PlayerIDs {string.Join(", ", player_ids)}.");
            return false;
        }
    }

    public int CreatePlayer(Player player, ulong content_id, bool set_timestamps = true)
    {
        const string checkExistenceSql = "SELECT id FROM players WHERE key = @key AND content_id = @content_id";
        var existingId = this.Connection.ExecuteScalar<int?>(checkExistenceSql, new { key = player.Key, content_id = content_id });

        if (existingId.HasValue)
        {
            return existingId.Value;
        }

        var playerDto = this.Mapper.Map<PlayerDTO>(player);
        if (set_timestamps)
        {
            SetCreateTimestamp(playerDto);
        }

        const string sql = @"
        -- lodestone_* are legacy NOT NULL columns that are no longer used, so they are always 0.
        INSERT INTO players (
            created,
            updated,
            last_alert_sent,
            first_seen,
            last_seen,
            customize,
            seen_count,
            overworld_seen_count,
            lodestone_status,
            lodestone_verified_on,
            free_company_state,
            free_company_tag,
            key,
            name,
            notes,
            lodestone_id,
            world_id,
            last_territory_type,
            content_id,
            entity_id)
        VALUES (
            @created,
            @updated,
            @last_alert_sent,
            @first_seen,
            @last_seen,
            @customize,
            @seen_count,
            @overworld_seen_count,
            0,
            0,
            @free_company_state,
            @free_company_tag,
            @key,
            @name,
            @notes,
            0,
            @world_id,
            @last_territory_type,
            @content_id,
            @entity_id)
        RETURNING id";

        var newId = this.Connection.ExecuteScalar<int>(sql, playerDto);
        return newId;
    }

    public Tuple<int, string> CreateExistingPlayer(Player player)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerRepository.CreatePlayer(): {player.Key}");
        using var transaction = this.Connection.BeginTransaction();
        try
        {
            const string checkExistenceSql = "SELECT id FROM players WHERE key = @key";
            var existingId = this.Connection.ExecuteScalar<int?>(checkExistenceSql, new { key = player.Key }, transaction);

            if (existingId.HasValue)
            {
                Plugin.PluginLog.Verbose($"CreatePlayer(): Player with Key {player.Key} already exists.");
                return new Tuple<int, string>(existingId.Value, string.Empty);
            }

            var playerDto = this.Mapper.Map<PlayerDTO>(player);

            const string sql = @"
            -- lodestone_* are legacy NOT NULL columns that are no longer used, so they are always 0.
            INSERT INTO players (
                id,
                created,
                updated,
                last_alert_sent,
                first_seen,
                last_seen,
                customize,
                seen_count,
                overworld_seen_count,
                lodestone_status,
                lodestone_verified_on,
                free_company_state,
                free_company_tag,
                key,
                name,
                notes,
                lodestone_id,
                world_id,
                last_territory_type,
                content_id,
                entity_id)
            VALUES (
                @id,
                @created,
                @updated,
                @last_alert_sent,
                @first_seen,
                @last_seen,
                @customize,
                @seen_count,
                @overworld_seen_count,
                0,
                0,
                @free_company_state,
                @free_company_tag,
                @key,
                @name,
                @notes,
                0,
                @world_id,
                @last_territory_type,
                @content_id,
                @entity_id)";

            this.Connection.Execute(sql, playerDto, transaction);

            var newId = this.Connection.ExecuteScalar<int>("SELECT last_insert_rowid()", transaction: transaction);

            transaction.Commit();
            return new Tuple<int, string>(newId, string.Empty);
        }
        catch (SQLiteException sqliteEx)
        {
            var playerDataJson = Newtonsoft.Json.JsonConvert.SerializeObject(player);
            var errorMsg = $"SQLite Error: {sqliteEx.ErrorCode} - {sqliteEx.Message} - {sqliteEx.InnerException} - {sqliteEx.StackTrace} - {playerDataJson}";
            Plugin.PluginLog.Error(errorMsg);
            transaction.Rollback();
            return new Tuple<int, string>(0, errorMsg);
        }
        catch (Exception ex)
        {
            var playerDataJson = Newtonsoft.Json.JsonConvert.SerializeObject(player);
            var errorMsg = $"General Error: {ex.Message} - {ex.InnerException} - {ex.StackTrace} - {playerDataJson}";
            Plugin.PluginLog.Error(ex, $"Failed to create new player with Key {player.Key}.", errorMsg);
            transaction.Rollback();
            return new Tuple<int, string>(0, errorMsg);
        }
    }

    #endregion
}
