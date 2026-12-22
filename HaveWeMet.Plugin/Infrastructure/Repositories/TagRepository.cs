using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;

using Dapper;
using FluentDapperLite.Repository;

namespace HaveWeMet;

public class TagRepository : BaseRepository
{
    #region Fields

    private const string InsertColumns = "name, color, description, icon_type, icon_id, type, game_id, is_hidden, is_default";
    private const string InsertValues = "@name, @color, @description, @icon_type, @icon_id, @type, @game_id, @is_hidden, @is_default";

    #endregion

    #region Constructors

    public TagRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Methods

    public void LinkPlayersToJobTags()
    {
        const string sql = @"
        INSERT OR IGNORE INTO player_tags (player_id, tag_id, created, updated)
        SELECT pe.player_id, t.id, MIN(pe.created), MIN(pe.created)
        FROM player_encounters pe
        JOIN tags t ON t.type = @type AND t.game_id = pe.job_id
        GROUP BY pe.player_id, t.id";
        this.Connection.Execute(sql, new { type = (int)TagType.Job });
    }

    public void LinkPlayersToDutyTags()
    {
        const string sql = @"
        INSERT OR IGNORE INTO player_tags (player_id, tag_id, created, updated)
        SELECT pe.player_id, t.id, MIN(pe.created), MIN(pe.created)
        FROM player_encounters pe
        JOIN encounters e ON e.id = pe.encounter_id
        JOIN tags t ON t.type = @type AND t.game_id = e.territory_type_id
        GROUP BY pe.player_id, t.id";
        this.Connection.Execute(sql, new { type = (int)TagType.Duty });
    }

    public List<uint> GetEncounterTerritoryIds()
    {
        return this.Connection.Query<uint>("SELECT DISTINCT territory_type_id FROM encounters").ToList();
    }

    public IEnumerable<Tag>? GetAllTags()
    {
        Plugin.PluginLog.Verbose("Entering TagRepository.GetAllTags().");
        try
        {
            const string sql = "SELECT * FROM tags";
            var tagDTOs = this.Connection.Query<TagDTO>(sql);
            return this.Mapper.Map<IEnumerable<Tag>>(tagDTOs);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to get all tags from the database.");
            return null;
        }
    }

    public int CreateTag(Tag new_tag)
    {
        const string sql =
            $"INSERT INTO tags ({InsertColumns}, created, updated) VALUES ({InsertValues}, @created, @updated) RETURNING id";

        var newTagDTO = this.Mapper.Map<TagDTO>(new_tag);
        SetCreateTimestamp(newTagDTO);

        return this.Connection.ExecuteScalar<int>(sql, newTagDTO);
    }

    public bool UpdateTag(Tag changed_tag)
    {
        Plugin.PluginLog.Verbose($"Entering TagRepository.UpdateTag(): {changed_tag.Name}.");
        try
        {
            var changedTagDTO = this.Mapper.Map<TagDTO>(changed_tag);
            SetUpdateTimestamp(changedTagDTO);
            const string sql = @"
            UPDATE tags
            SET name = @name, color = @color, description = @description, icon_type = @icon_type,
                icon_id = @icon_id, is_hidden = @is_hidden, updated = @updated
            WHERE id = @id";
            this.Connection.Execute(sql, changedTagDTO);
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to update tag {changed_tag.Name}.", changed_tag);
            return false;
        }
    }

    public bool DeleteTag(int tag_id)
    {
        Plugin.PluginLog.Verbose($"Entering TagRepository.DeleteTag(): {tag_id}.");
        try
        {
            const string sql = "DELETE FROM tags WHERE id = @id";
            this.Connection.Execute(sql, new { id = tag_id });
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to delete tag by ID {tag_id}.");
            return false;
        }
    }

    public bool CreateTags(List<Tag> tags)
    {
        Plugin.PluginLog.Verbose($"Entering TagRepository.CreateTags(): {tags.Count}.");
        using var transaction = this.Connection.BeginTransaction();
        try
        {
            const string sql = $"INSERT INTO tags (id, {InsertColumns}, created, updated) VALUES (@id, {InsertValues}, @created, @updated)";

            var tagDTOs = tags.Select(this.Mapper.Map<TagDTO>)
                              .ToList();
            this.Connection.Execute(sql, tagDTOs, transaction);

            transaction.Commit();
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to create tags.");
            transaction.Rollback();
            return false;
        }
    }

    #endregion
}
