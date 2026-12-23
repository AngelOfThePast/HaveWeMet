using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;
using Dapper;

namespace HaveWeMet;

public class TagRepository : RepositoryBase
{
    #region Fields

    private const string InsertColumns = "name, color, description, icon_type, icon_id, type, game_id, is_hidden, is_default";
    private const string InsertValues = "@name, @color, @description, @icon_type, @icon_id, @type, @game_id, @is_hidden, @is_default";

    #endregion

    #region Constructors

    public TagRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Get

    public List<uint> GetEncounterTerritoryIds() => this.Connection.Query<uint>("SELECT DISTINCT territory_type_id FROM encounters").ToList();

    public List<Tag> GetAllTags()
    {
        const string sql = "SELECT * FROM tags";
        return this.ReadAs<TagDTO, Tag>(sql, null, "get all tags from the database");
    }

    #endregion

    #region Add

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

    public int CreateTag(Tag new_tag)
    {
        const string sql =
            $"INSERT INTO tags ({InsertColumns}, created, updated) VALUES ({InsertValues}, @created, @updated) RETURNING id";

        var newTagDTO = this.Mapper.Map<TagDTO>(new_tag);
        SetCreateTimestamp(newTagDTO);

        return this.Connection.ExecuteScalar<int>(sql, newTagDTO);
    }

    #endregion

    #region Update

    public bool UpdateTag(Tag changed_tag)
    {
        var changedTagDTO = this.Mapper.Map<TagDTO>(changed_tag);
        SetUpdateTimestamp(changedTagDTO);
        const string sql = @"
        UPDATE tags
        SET name = @name, color = @color, description = @description, icon_type = @icon_type,
            icon_id = @icon_id, is_hidden = @is_hidden, updated = @updated
        WHERE id = @id";
        return this.Run(sql, changedTagDTO, $"update tag {changed_tag.Name}");
    }

    #endregion

    #region Delete

    public bool DeleteTag(int tag_id)
    {
        const string sql = "DELETE FROM tags WHERE id = @id";
        return this.Run(sql, new { id = tag_id }, $"delete tag by ID {tag_id}");
    }

    #endregion
}
