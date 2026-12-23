using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;
using Dapper;

namespace HaveWeMet;

public class SocialListMemberRepository : RepositoryBase
{
    #region Constructors

    public SocialListMemberRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Get

    public List<SocialListMember> GetSocialListMembers(int social_list_id)
    {
        const string sql = "SELECT * FROM social_list_members WHERE social_list_id = @social_list_id";
        return this.Connection.Query<SocialListMemberDTO>(sql, new { social_list_id }).Select(d => this.Mapper.Map<SocialListMember>(d))
                                                                                      .ToList();
    }

    #endregion

    #region Add

    public int CreateSocialListMember(SocialListMember member)
    {
        var newMemberDTO = this.Mapper.Map<SocialListMemberDTO>(member);
        SetCreateTimestamp(newMemberDTO);
        const string sql = @"
            INSERT INTO social_list_members (content_id, key, name, world_id, page_number, social_list_id, created, updated)
            VALUES (@content_id, @key, @name, @world_id, @page_number, @social_list_id, @created, @updated)
            RETURNING id;";
        return this.Connection.ExecuteScalar<int>(sql, newMemberDTO);
    }

    #endregion

    #region Update

    public void UpdateSocialListMember(SocialListMember member)
    {
        var changedMemberDTO = this.Mapper.Map<SocialListMemberDTO>(member);
        SetUpdateTimestamp(changedMemberDTO);
        const string sql = "UPDATE social_list_members SET key = @key, name = @name, world_id = @world_id, page_number = @page_number, updated = @updated WHERE id = @id";
        this.Connection.Execute(sql, changedMemberDTO);
    }

    #endregion

    #region Delete

    public void DeleteSocialListMember(int member_id)
    {
        const string sql = "DELETE FROM social_list_members WHERE id = @id";
        this.Connection.Execute(sql, new { id = member_id });
    }

    public void DeleteSocialListMembers(int social_list_id)
    {
        const string sql = "DELETE FROM social_list_members WHERE social_list_id = @id";
        this.Connection.Execute(sql, new { id = social_list_id });
    }

    #endregion
}
