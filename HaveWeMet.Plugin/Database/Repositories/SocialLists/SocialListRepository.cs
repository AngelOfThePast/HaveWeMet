using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;
using Dapper;

namespace HaveWeMet;

public class SocialListRepository : RepositoryBase
{
    #region Constructors

    public SocialListRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Get

    public SocialList? GetSocialList(int social_list_id)
    {
        const string sql = "SELECT * FROM social_lists WHERE id = @id";
        var savedListDTO = this.Connection.QuerySingleOrDefault<SocialListDTO>(sql, new { id = social_list_id });
        return savedListDTO == null ? null : this.ToModel(savedListDTO);
    }

    public SocialList? GetSocialList(ulong content_id, SocialListType social_list_type)
    {
        const string sql = "SELECT * FROM social_lists WHERE content_id = @content_id AND list_type = @list_type";
        var savedListDTO = this.Connection.QuerySingleOrDefault<SocialListDTO>(sql, new { content_id, list_type = social_list_type });
        return savedListDTO == null ? null : this.ToModel(savedListDTO);
    }

    public SocialList? GetSocialList(ulong content_id, SocialListType social_list_type, ushort list_number, uint data_center_id)
    {
        const string sql = "SELECT * FROM social_lists WHERE content_id = @content_id AND list_type = @list_type AND data_center_id = @data_center_id AND list_number = @list_number";
        var savedListDTO = this.Connection.QuerySingleOrDefault<SocialListDTO>(sql, new { content_id, list_type = social_list_type, data_center_id, list_number });
        return savedListDTO == null ? null : this.ToModel(savedListDTO);
    }

    public SocialList? GetSocialList(ulong content_id, SocialListType social_list_type, ushort list_number)
    {
        const string sql = "SELECT * FROM social_lists WHERE content_id = @content_id AND list_type = @list_type AND list_number = @list_number";
        var savedListDTO = this.Connection.QuerySingleOrDefault<SocialListDTO>(sql, new { content_id, list_type = social_list_type, list_number });
        return savedListDTO == null ? null : this.ToModel(savedListDTO);
    }

    public List<SocialList> GetSocialLists(ulong content_id)
    {
        const string sql = "SELECT * FROM social_lists WHERE content_id = @content_id";
        return this.Connection.Query<SocialListDTO>(sql, new { content_id }).Select(this.ToModel)
                                                                            .ToList();
    }

    private SocialList ToModel(SocialListDTO social_list_dto)
    {
        var loadedList = this.Mapper.Map<SocialList>(social_list_dto);
        const string sql = "SELECT category_id FROM social_list_default_groups WHERE social_list_id = @socialListId";
        loadedList.DefaultGroupIds = this.Connection.Query<int>(sql, new { socialListId = loadedList.Id }).ToList();
        return loadedList;
    }

    #endregion

    #region Add

    public int CreateSocialList(SocialList social_list)
    {
        var newListDTO = this.Mapper.Map<SocialListDTO>(social_list);
        SetCreateTimestamp(newListDTO);
        const string sql = @"
            INSERT INTO social_lists (content_id, list_type, data_center_id, list_number, page_count, add_players, sync_with_category, page_last_updated, created, updated)
            VALUES (@content_id, @list_type, @data_center_id, @list_number, @page_count, @add_players, @sync_with_category, @page_last_updated, @created, @updated) RETURNING id";
        using var turn = SaveTurn.EnterScope();
        using var transaction = this.Connection.BeginTransaction();
        var newListId = this.ExecuteScalar<int>(sql, newListDTO, transaction);
        this.ReplaceDefaultGroupIds(newListId, social_list.DefaultGroupIds, transaction);
        transaction.Commit();
        return newListId;
    }

    #endregion

    #region Update

    public void UpdateSocialList(SocialList social_list)
    {
        var changedListDTO = this.Mapper.Map<SocialListDTO>(social_list);
        SetUpdateTimestamp(changedListDTO);
        const string sql = @"
            UPDATE social_lists
            SET list_type = @list_type,
                data_center_id = @data_center_id,
                page_count = @page_count,
                add_players = @add_players,
                sync_with_category = @sync_with_category,
                page_last_updated = @page_last_updated,
                updated = @updated
            WHERE id = @id;";
        using var turn = SaveTurn.EnterScope();
        using var transaction = this.Connection.BeginTransaction();
        this.Execute(sql, changedListDTO, transaction);
        this.ReplaceDefaultGroupIds(social_list.Id, social_list.DefaultGroupIds, transaction);
        transaction.Commit();
    }

    #endregion

    #region Delete

    public void DeleteSocialList(int social_list_id)
    {
        this.Execute("DELETE FROM social_list_default_groups WHERE social_list_id = @id; DELETE FROM social_lists WHERE id = @id;", new { id = social_list_id });
    }

    public void RemoveDefaultGroup(int group_id)
    {
        const string sql = "DELETE FROM social_list_default_groups WHERE category_id = @categoryId";
        this.Execute(sql, new { categoryId = group_id });
    }

    #endregion

    #region Helpers

    private void ReplaceDefaultGroupIds(int social_list_id, IEnumerable<int> group_ids, IDbTransaction transaction)
    {
        this.Execute("DELETE FROM social_list_default_groups WHERE social_list_id = @socialListId", new { socialListId = social_list_id }, transaction);
        this.Execute(
            "INSERT INTO social_list_default_groups (social_list_id, category_id) VALUES (@socialListId, @categoryId)",
            group_ids.Distinct()
                     .Select(i => new { socialListId = social_list_id, categoryId = i }), transaction);
    }

    #endregion
}
