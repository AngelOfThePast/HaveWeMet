using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;
using Dapper;

namespace HaveWeMet;

public class PlayerRepository : RepositoryBase
{
    #region Properties

    private static string[] LinkedTables { get; } = ["player_customize_histories", "player_name_world_histories", "player_group_sources", "player_config", "player_tags", "encounter_event_players", "interactions", "player_encounters"];

    #endregion

    #region Constructors

    public PlayerRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Get

    public IEnumerable<Player> GetAllPlayersWithRelations()
    {
        try
        {
            var players = this.Connection.Query<PlayerDTO>("SELECT * FROM players").Select(this.NewPlayer)
                                                                                   .ToDictionary(p => p.Id);
            this.AssignTags(players);
            this.AssignGroups(players);
            this.AssignConfigs(players);
            return players.Values;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to fetch all players with relations.");
            return [];
        }
    }

    private Player NewPlayer(PlayerDTO saved_player)
    {
        var player = this.Mapper.Map<Player>(saved_player);
        player.AssignedTags = [];
        player.AssignedGroups = [];
        player.PlayerConfig = new PlayerConfig(PlayerConfigType.Player) { PlayerId = player.Id };
        return player;
    }

    private void AssignTags(Dictionary<int, Player> players)
    {
        var tagsById = this.Connection.Query<TagDTO>("SELECT * FROM tags").ToDictionary(t => t.id, t => this.Mapper.Map<Tag>(t));
        foreach (var assignedTag in this.Connection.Query<PlayerTagDTO>("SELECT * FROM player_tags").Where(t => players.ContainsKey(t.player_id) && tagsById.ContainsKey(t.tag_id)))
        {
            var player = players[assignedTag.player_id];
            player.AssignedTags.Add(tagsById[assignedTag.tag_id]);
            if (assignedTag.visibility != (int)TagVisibility.Inherit)
            {
                player.TagVisibilities[assignedTag.tag_id] = (TagVisibility)assignedTag.visibility;
            }
        }
    }

    private void AssignGroups(Dictionary<int, Player> players)
    {
        var groupsById = this.Connection.Query<GroupDTO>("SELECT * FROM categories").ToDictionary(g => g.id, g => this.Mapper.Map<Group>(g));
        foreach (var groupConfig in this.Connection.Query<PlayerConfigDTO>("SELECT * FROM player_config WHERE category_id IS NOT NULL"))
        {
            if (groupsById.TryGetValue(groupConfig.category_id!.Value, out var configuredGroup))
            {
                configuredGroup.PlayerConfig = this.Mapper.Map<PlayerConfig>(groupConfig);
            }
        }

        const string sql = "SELECT player_id, category_id, source_type, source_id FROM player_group_sources";
        foreach (var savedLink in this.Connection.Query<PlayerGroupSourceDTO>(sql).Where(s => players.ContainsKey(s.player_id) && groupsById.ContainsKey(s.category_id)))
        {
            var player = players[savedLink.player_id];
            player.GroupLinks.Add(new GroupAssignment(savedLink.category_id, new GroupSource((GroupSourceType)savedLink.source_type, savedLink.source_id)));
            if (player.AssignedGroups.All(g => g.Id != savedLink.category_id))
            {
                player.AssignedGroups.Add(groupsById[savedLink.category_id]);
            }
        }
    }

    private void AssignConfigs(Dictionary<int, Player> players)
    {
        foreach (var savedConfig in this.Connection.Query<PlayerConfigDTO>("SELECT * FROM player_config WHERE player_id IS NOT NULL"))
        {
            if (players.TryGetValue((int)savedConfig.player_id!, out var player))
            {
                player.PlayerConfig = this.Mapper.Map<PlayerConfig>(savedConfig);
            }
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
        return player_ids.Chunk(500)
                         .SelectMany(c => this.Connection.Query<int>(sql, new { player_ids = c, custom_tag = (int)TagType.Custom, location_default = (int)GroupSourceType.LocationDefault }))
                         .ToList();
    }

    #endregion

    #region Add

    public int CreatePlayer(Player new_player, ulong content_id, bool set_timestamps = true)
    {
        const string checkExistenceSql = "SELECT id FROM players WHERE key = @key AND content_id = @content_id";
        var existingId = this.ExecuteScalar<int?>(checkExistenceSql, new { key = new_player.Key, content_id });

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

        return this.ExecuteScalar<int>(sql, newPlayerDTO);
    }

    #endregion

    #region Update

    public bool UpdatePlayer(Player changed_player)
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
        return this.Run(sql, changedPlayerDTO, $"update player with PlayerID {changed_player.Id} ({changed_player.Key})");
    }

    // Counts are only ever added to, since a deleted encounter can lower them here before the player list has loaded again.
    public bool AddToCounts(int player_id, int meetings, int passes)
    {
        const string sql = @"
        UPDATE players
        SET
            seen_count = MAX(0, seen_count + @meetings),
            overworld_seen_count = MAX(0, overworld_seen_count + @passes)
        WHERE id = @player_id";
        return this.Run(sql, new { player_id, meetings, passes }, $"count {meetings} meetings and {passes} passes for player {player_id}");
    }

    #endregion

    #region Delete

    public bool DeletePlayersWithRelations(List<int> player_ids)
    {
        using var turn = SaveTurn.EnterScope();
        using var transaction = this.Connection.BeginTransaction();
        try
        {
            foreach (var table in LinkedTables)
            {
                this.Execute($"DELETE FROM {table} WHERE player_id IN @player_ids", new { player_ids }, transaction);
            }

            this.Execute("DELETE FROM interactions WHERE target_player_id IN @player_ids", new { player_ids }, transaction);
            this.Execute("DELETE FROM encounters WHERE interaction = 1 AND NOT EXISTS (SELECT 1 FROM player_encounters WHERE encounter_id = encounters.id)", null, transaction);
            this.Execute("DELETE FROM players WHERE id IN @player_ids", new { player_ids }, transaction);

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

    #endregion
}
