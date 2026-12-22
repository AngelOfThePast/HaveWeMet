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
            foreach (var dto in this.Connection.Query<PlayerDTO>(playerSql))
            {
                var player = this.Mapper.Map<Player>(dto);
                player.AssignedTags = new List<Tag>();
                player.AssignedGroups = new List<Group>();
                player.PlayerConfig = new PlayerConfig(PlayerConfigType.Player)
                {
                    PlayerId = player.Id,
                };
                players.Add(player.Id, player);
            }

            var playerTags = this.Connection.Query<TagDTO>("SELECT * FROM tags")
                                         .ToDictionary<TagDTO, int, Tag>(t => t.id, t => this.Mapper.Map<Tag>(t));

            var groupsById = this.Connection.Query<GroupDTO>("SELECT * FROM categories")
                                              .ToDictionary<GroupDTO, int, Group>(c => c.id, c => this.Mapper.Map<Group>(c));

            const string tagSql = "SELECT * FROM player_tags";
            foreach (var dto in this.Connection.Query<PlayerTagDTO>(tagSql))
            {
                if (players.TryGetValue(dto.player_id, out var player))
                {
                    player.AssignedTags.Add(playerTags[dto.tag_id]);
                    if (dto.visibility != (int)TagVisibility.Inherit)
                    {
                        player.TagVisibilities[dto.tag_id] = (TagVisibility)dto.visibility;
                    }
                }
            }

            const string groupConfigSql = "SELECT * FROM player_config WHERE category_id IS NOT NULL";
            var configsByGroup = this.Connection.Query<PlayerConfigDTO>(groupConfigSql)
                .Where(d => d.category_id.HasValue)
                .ToDictionary(
                    d => d.category_id!.Value,
                    d => this.Mapper.Map<PlayerConfig>(d));

            const string groupSql = "SELECT player_id, category_id, source_type, source_id FROM player_group_sources";
            foreach (var dto in this.Connection.Query<PlayerGroupSourceDTO>(groupSql))
            {
                if (players.TryGetValue(dto.player_id, out var player))
                {
                    player.GroupLinks.Add(new GroupAssignment(dto.category_id, new GroupSource((GroupSourceType)dto.source_type, dto.source_id)));
                    if (player.AssignedGroups.Any(a => a.Id == dto.category_id))
                    {
                        continue;
                    }

                    var assignedGroup = groupsById[dto.category_id];
                    if (configsByGroup.TryGetValue(assignedGroup.Id, out var config))
                    {
                        assignedGroup.PlayerConfig = config;
                    }

                    player.AssignedGroups.Add(assignedGroup);
                }
            }

            const string configSql = "SELECT * FROM player_config";
            foreach (var dto in this.Connection.Query<PlayerConfigDTO>(configSql))
            {
                if (dto.player_id is null or 0)
                {
                    continue;
                }

                if (players.TryGetValue((int)dto.player_id, out var player))
                {
                    player.PlayerConfig = this.Mapper.Map<PlayerConfig>(dto);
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

    public bool UpdatePlayer(Player changed_player)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerRepository.UpdatePlayer(): {changed_player.Id}");
        try
        {
            var changedPlayerDTO = this.Mapper.Map<PlayerDTO>(changed_player);
            SetUpdateTimestamp(changedPlayerDTO);
            const string sql = @"
        UPDATE players
        SET
            key = @key,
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
            this.Connection.Execute(sql, changedPlayerDTO);
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to update player with PlayerID {changed_player.Id} ({changed_player.Key}).");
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

    public int CreatePlayer(Player new_player, ulong content_id, bool set_timestamps = true)
    {
        const string checkExistenceSql = "SELECT id FROM players WHERE key = @key AND content_id = @content_id";
        var existingId = this.Connection.ExecuteScalar<int?>(checkExistenceSql, new { key = new_player.Key, content_id = content_id });

        if (existingId.HasValue)
        {
            return existingId.Value;
        }

        var newPlayerDTO = this.Mapper.Map<PlayerDTO>(new_player);
        if (set_timestamps)
        {
            SetCreateTimestamp(newPlayerDTO);
        }

        const string sql = @"
        -- lodestone_* are legacy NOT NULL columns that are no longer used, so they are always 0.
        INSERT INTO players (
            created,
            updated,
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

        return this.Connection.ExecuteScalar<int>(sql, newPlayerDTO);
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

            var existingPlayerDTO = this.Mapper.Map<PlayerDTO>(player);

            const string sql = @"
            -- lodestone_* are legacy NOT NULL columns that are no longer used, so they are always 0.
            INSERT INTO players (
                id,
                created,
                updated,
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

            this.Connection.Execute(sql, existingPlayerDTO, transaction);

            var newId = this.Connection.ExecuteScalar<int>("SELECT last_insert_rowid()", transaction: transaction);

            transaction.Commit();
            return new Tuple<int, string>(newId, string.Empty);
        }
        catch (SQLiteException sqliteEx)
        {
            var playerDataJson = Newtonsoft.Json.JsonConvert.SerializeObject(player);
            var errorMessage = $"SQLite Error: {sqliteEx.ErrorCode} - {sqliteEx.Message} - {sqliteEx.InnerException} - {sqliteEx.StackTrace} - {playerDataJson}";
            Plugin.PluginLog.Error(errorMessage);
            transaction.Rollback();
            return new Tuple<int, string>(0, errorMessage);
        }
        catch (Exception ex)
        {
            var playerDataJson = Newtonsoft.Json.JsonConvert.SerializeObject(player);
            var errorMessage = $"General Error: {ex.Message} - {ex.InnerException} - {ex.StackTrace} - {playerDataJson}";
            Plugin.PluginLog.Error(ex, $"Failed to create new player with Key {player.Key}.", errorMessage);
            transaction.Rollback();
            return new Tuple<int, string>(0, errorMessage);
        }
    }

    #endregion
}
