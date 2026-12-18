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

    public SocialList? GetSocialList(ulong contentId, SocialListType socialListType)
    {
        const string sql = "SELECT * FROM social_lists WHERE content_id = @content_id AND list_type = @list_type";
        var socialListDTO = this.Connection.QuerySingleOrDefault<SocialListDTO>(sql, new { content_id = contentId, list_type = socialListType });
        return socialListDTO == null ? null : this.ToModel(socialListDTO);
    }

    public List<SocialList> GetSocialLists(ulong contentId)
    {
        const string sql = "SELECT * FROM social_lists WHERE content_id = @content_id";
        var socialListDTOs = this.Connection.Query<SocialListDTO>(sql, new { content_id = contentId }).ToList();
        return socialListDTOs.Select(this.ToModel).ToList();
    }

    public SocialList? GetSocialList(ulong contentId, SocialListType socialListType, ushort listNumber, uint dataCenterId)
    {
        const string sql = "SELECT * FROM social_lists WHERE content_id = @content_id AND list_type = @list_type AND data_center_id = @data_center_id AND list_number = @list_number";
        var socialListDTO = this.Connection.QuerySingleOrDefault<SocialListDTO>(sql, new { content_id = contentId, list_type = socialListType, data_center_id = dataCenterId, list_number = listNumber });
        return socialListDTO == null ? null : this.ToModel(socialListDTO);
    }

    public SocialList? GetSocialList(ulong contentId, SocialListType socialListType, ushort listNumber)
    {
        const string sql = "SELECT * FROM social_lists WHERE content_id = @content_id AND list_type = @list_type AND list_number = @list_number";
        var socialListDTO = this.Connection.QuerySingleOrDefault<SocialListDTO>(sql, new { content_id = contentId, list_type = socialListType, list_number = listNumber });
        return socialListDTO == null ? null : this.ToModel(socialListDTO);
    }

    public int CreateSocialList(SocialList socialList)
    {
        var socialListDTO = this.Mapper.Map<SocialListDTO>(socialList);
        SetCreateTimestamp(socialListDTO);
        const string sql = @"
            INSERT INTO social_lists (content_id, list_type, data_center_id, list_number, page_count, add_players, sync_with_category, page_last_updated, created, updated)
            VALUES (@content_id, @list_type, @data_center_id, @list_number, @page_count, @add_players, @sync_with_category, @page_last_updated, @created, @updated) RETURNING id";
        var id = this.Connection.ExecuteScalar<int>(sql, socialListDTO);
        this.ReplaceDefaultCategoryIds(id, socialList.DefaultCategoryIds);
        return id;
    }

    public void UpdateSocialList(SocialList socialList)
    {
        var socialListDTO = this.Mapper.Map<SocialListDTO>(socialList);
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
        this.ReplaceDefaultCategoryIds(socialList.Id, socialList.DefaultCategoryIds);
    }

    public void DeleteSocialList(int id)
    {
        this.Connection.Execute("DELETE FROM social_list_default_groups WHERE social_list_id = @id", new { id });
        this.Connection.Execute("DELETE FROM social_lists WHERE id = @id", new { id });
    }

    public void RemoveDefaultCategory(int categoryId)
    {
        const string sql = "DELETE FROM social_list_default_groups WHERE category_id = @categoryId";
        this.Connection.Execute(sql, new { categoryId });
    }

    private SocialList ToModel(SocialListDTO socialListDTO)
    {
        var socialList = this.Mapper.Map<SocialList>(socialListDTO);
        socialList.DefaultCategoryIds = this.GetDefaultCategoryIds(socialList.Id);
        return socialList;
    }

    private List<int> GetDefaultCategoryIds(int socialListId)
    {
        const string sql = "SELECT category_id FROM social_list_default_groups WHERE social_list_id = @socialListId";
        return this.Connection.Query<int>(sql, new { socialListId }).ToList();
    }

    private void ReplaceDefaultCategoryIds(int socialListId, IEnumerable<int> categoryIds)
    {
        this.Connection.Execute("DELETE FROM social_list_default_groups WHERE social_list_id = @socialListId", new { socialListId });
        this.Connection.Execute(
            "INSERT INTO social_list_default_groups (social_list_id, category_id) VALUES (@socialListId, @categoryId)",
            categoryIds.Distinct().Select(categoryId => new { socialListId, categoryId }));
    }

    #endregion
}
