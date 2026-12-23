using System.Collections.Generic;
using System.Data;
using AutoMapper;

namespace HaveWeMet;

public class GroupRepository : RepositoryBase
{
    #region Constructors

    public GroupRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Get

    public List<Group> GetAllGroups()
    {
        const string sql = "SELECT * FROM categories";
        return this.ReadAs<GroupDTO, Group>(sql, null, "get all groups");
    }

    #endregion

    #region Add

    public int CreateGroup(Group new_group)
    {
        var newGroupDTO = this.Mapper.Map<GroupDTO>(new_group);
        SetCreateTimestamp(newGroupDTO);
        const string insertSql = "INSERT INTO categories (name, rank, social_list_id, has_settings, created, updated) VALUES (@name, @rank, @social_list_id, @has_settings, @created, @updated) RETURNING id";

        return this.Insert(insertSql, newGroupDTO, "create new group");
    }

    #endregion

    #region Update

    public bool UpdateGroup(Group changed_group)
    {
        var changedGroupDTO = this.Mapper.Map<GroupDTO>(changed_group);
        SetUpdateTimestamp(changedGroupDTO);
        const string sql = "UPDATE categories SET name = @name, rank = @rank, social_list_id = @social_list_id, has_settings = @has_settings, updated = @updated WHERE id = @id";
        return this.Run(sql, changedGroupDTO, "update group");
    }

    #endregion

    #region Delete

    public bool DeleteGroup(int group_id)
    {
        const string sql = "DELETE FROM categories WHERE id = @id";
        return this.Run(sql, new { id = group_id }, $"delete group by id {group_id}");
    }

    #endregion
}
