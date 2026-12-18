using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;
using Dapper;
using FluentDapperLite.Repository;

namespace HaveWeMet;

public class SocialListRepository : BaseRepository
{
    #region Constructors

    public SocialListRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Methods

    public SocialList? GetSocialList(int id)
    {
        const string sql = "SELECT * FROM social_lists WHERE id = @id";
        var socialListDTO = this.Connection.QuerySingleOrDefault<SocialListDTO>(sql, new { id });
        return socialListDTO == null ? null : this.ToModel(socialListDTO);
    }

    public SocialList? GetSocialList(ulong content_id, SocialListType social_list_type)
    {
        const string sql = "SELECT * FROM social_lists WHERE content_id = @content_id AND list_type = @list_type";
        var socialListDTO = this.Connection.QuerySingleOrDefault<SocialListDTO>(sql, new { content_id = content_id, list_type = social_list_type });
        return socialListDTO == null ? null : this.ToModel(socialListDTO);
    }

    public List<SocialList> GetSocialLists(ulong content_id)
    {
        const string sql = "SELECT * FROM social_lists WHERE content_id = @content_id";
        var socialListDTOs = this.Connection.Query<SocialListDTO>(sql, new { content_id = content_id }).ToList();
        return socialListDTOs.Select(this.ToModel)
                             .ToList();
    }

    public SocialList? GetSocialList(ulong content_id, SocialListType social_list_type, ushort list_number, uint data_center_id)
    {
        const string sql = "SELECT * FROM social_lists WHERE content_id = @content_id AND list_type = @list_type AND data_center_id = @data_center_id AND list_number = @list_number";
        var socialListDTO = this.Connection.QuerySingleOrDefault<SocialListDTO>(sql, new { content_id = content_id, list_type = social_list_type, data_center_id = data_center_id, list_number = list_number });
        return socialListDTO == null ? null : this.ToModel(socialListDTO);
    }

    public SocialList? GetSocialList(ulong content_id, SocialListType social_list_type, ushort list_number)
    {
        const string sql = "SELECT * FROM social_lists WHERE content_id = @content_id AND list_type = @list_type AND list_number = @list_number";
        var socialListDTO = this.Connection.QuerySingleOrDefault<SocialListDTO>(sql, new { content_id = content_id, list_type = social_list_type, list_number = list_number });
        return socialListDTO == null ? null : this.ToModel(socialListDTO);
    }

    public int CreateSocialList(SocialList social_list)
    {
        var socialListDTO = this.Mapper.Map<SocialListDTO>(social_list);
        SetCreateTimestamp(socialListDTO);
        const string sql = @"
            INSERT INTO social_lists (content_id, list_type, data_center_id, list_number, page_count, add_players, sync_with_category, page_last_updated, created, updated)
            VALUES (@content_id, @list_type, @data_center_id, @list_number, @page_count, @add_players, @sync_with_category, @page_last_updated, @created, @updated) RETURNING id";
        var id = this.Connection.ExecuteScalar<int>(sql, socialListDTO);
        this.ReplaceDefaultCategoryIds(id, social_list.DefaultCategoryIds);
        return id;
    }

    public void UpdateSocialList(SocialList social_list)
    {
        var socialListDTO = this.Mapper.Map<SocialListDTO>(social_list);
        SetUpdateTimestamp(socialListDTO);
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
        this.Connection.Execute(sql, socialListDTO);
        this.ReplaceDefaultCategoryIds(social_list.Id, social_list.DefaultCategoryIds);
    }

    public void DeleteSocialList(int id)
    {
        this.Connection.Execute("DELETE FROM social_list_default_groups WHERE social_list_id = @id", new { id });
        this.Connection.Execute("DELETE FROM social_lists WHERE id = @id", new { id });
    }

    public void RemoveDefaultCategory(int category_id)
    {
        const string sql = "DELETE FROM social_list_default_groups WHERE category_id = @categoryId";
        this.Connection.Execute(sql, new { categoryId = category_id });
    }

    private SocialList ToModel(SocialListDTO social_list_dto)
    {
        var socialList = this.Mapper.Map<SocialList>(social_list_dto);
        socialList.DefaultCategoryIds = this.GetDefaultCategoryIds(socialList.Id);
        return socialList;
    }

    private List<int> GetDefaultCategoryIds(int social_list_id)
    {
        const string sql = "SELECT category_id FROM social_list_default_groups WHERE social_list_id = @socialListId";
        return this.Connection.Query<int>(sql, new { socialListId = social_list_id }).ToList();
    }

    private void ReplaceDefaultCategoryIds(int social_list_id, IEnumerable<int> category_ids)
    {
        this.Connection.Execute("DELETE FROM social_list_default_groups WHERE social_list_id = @socialListId", new { socialListId = social_list_id });
        this.Connection.Execute(
            "INSERT INTO social_list_default_groups (social_list_id, category_id) VALUES (@socialListId, @categoryId)",
            category_ids.Distinct()
                        .Select(c => new { socialListId = social_list_id, c }));
    }

    #endregion
}
