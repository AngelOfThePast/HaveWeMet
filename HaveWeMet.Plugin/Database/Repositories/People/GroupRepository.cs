using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;

using Dapper;
using FluentDapperLite.Repository;

namespace HaveWeMet;

public class GroupRepository : BaseRepository
{
    #region Constructors

    public GroupRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Methods

    public IEnumerable<Group>? GetAllGroups()
    {
        Plugin.PluginLog.Verbose("Entering GroupRepository.GetAllGroups()");
        try
        {
            const string sql = "SELECT * FROM categories";
            return this.Connection.Query<GroupDTO>(sql).Select(d => this.Mapper.Map<Group>(d))
                                                       .ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to get all groups.");
            return null;
        }
    }

    public int CreateGroup(Group new_group)
    {
        Plugin.PluginLog.Verbose($"Entering GroupRepository.CreateGroup(): {new_group.Name}");
        try
        {
            var newGroupDTO = this.Mapper.Map<GroupDTO>(new_group);
            SetCreateTimestamp(newGroupDTO);
            const string insertSql = "INSERT INTO categories (name, rank, social_list_id, has_settings, created, updated) VALUES (@name, @rank, @social_list_id, @has_settings, @created, @updated) RETURNING id";

            return this.Connection.ExecuteScalar<int>(insertSql, newGroupDTO);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to create new group.", new_group);
            return 0;
        }
    }

    public bool UpdateGroup(Group changed_group)
    {
        Plugin.PluginLog.Verbose($"Entering GroupRepository.UpdateGroup(): {changed_group.Name}");
        try
        {
            var changedGroupDTO = this.Mapper.Map<GroupDTO>(changed_group);
            SetUpdateTimestamp(changedGroupDTO);
            const string sql = "UPDATE categories SET name = @name, rank = @rank, social_list_id = @social_list_id, has_settings = @has_settings, updated = @updated WHERE id = @id";
            this.Connection.Execute(sql, changedGroupDTO);
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to update group.", changed_group);
            return false;
        }
    }

    public bool DeleteGroup(int group_id)
    {
        Plugin.PluginLog.Verbose($"Entering GroupRepository.DeleteGroup(): {group_id}");
        try
        {
            const string sql = "DELETE FROM categories WHERE id = @id";
            this.Connection.Execute(sql, new { id = group_id });
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"DeleteGroup: Failed to delete group by id {group_id}.");
            return false;
        }
    }

    public bool SaveGroups(IEnumerable<Group> groups)
    {
        Plugin.PluginLog.Verbose("Entering GroupRepository.SaveGroups()");
        using var transaction = this.Connection.BeginTransaction();
        try
        {
            const string sql = @"
                    INSERT INTO categories (
                        name,
                        rank,
                        social_list_id,
                        has_settings,
                        created,
                        updated)
                    VALUES (
                        @name,
                        @rank,
                        @social_list_id,
                        @has_settings,
                        @created,
                        @updated)";

            var groupDTOs = groups.Select(this.Mapper.Map<GroupDTO>)
                                  .ToList();
            this.Connection.Execute(sql, groupDTOs, transaction);

            transaction.Commit();

            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to insert groups.");
            transaction.Rollback();
            return false;
        }
    }

    #endregion
}
