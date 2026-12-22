using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;
using Dapper;
using FluentDapperLite.Repository;

namespace HaveWeMet;

public class SocialListMemberRepository : BaseRepository
{
    #region Constructors

    public SocialListMemberRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Methods

    public List<SocialListMember> GetSocialListMembers(int social_list_id)
    {
        const string sql = "SELECT * FROM social_list_members WHERE social_list_id = @social_list_id";
        return this.Connection.Query<SocialListMemberDTO>(sql, new { social_list_id = social_list_id }).Select(d => this.Mapper.Map<SocialListMember>(d))
                                                                                                       .ToList();
    }

    public List<SocialListMember> GetSocialListMembers(int social_list_id, int page_number)
    {
        const string sql = "SELECT * FROM social_list_members WHERE social_list_id = @social_list_id AND page_number = @page_number";
        return this.Connection.Query<SocialListMemberDTO>(sql, new { social_list_id = social_list_id, page_number = page_number }).Select(d => this.Mapper.Map<SocialListMember>(d))
                                                                                                                                  .ToList();
    }

    public int CreateSocialListMember(SocialListMember member)
    {
        var socialListMemberDTO = this.Mapper.Map<SocialListMemberDTO>(member);
        SetCreateTimestamp(socialListMemberDTO);
        const string sql = @"
            INSERT INTO social_list_members (content_id, key, name, world_id, page_number, social_list_id, created, updated)
            VALUES (@content_id, @key, @name, @world_id, @page_number, @social_list_id, @created, @updated)
            RETURNING id;";
        return this.Connection.ExecuteScalar<int>(sql, socialListMemberDTO);
    }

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
