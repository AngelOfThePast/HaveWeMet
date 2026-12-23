using System.Data;
using AutoMapper;
using Dapper;

namespace HaveWeMet;

public class PlayerTagRepository : RepositoryBase
{
    #region Constructors

    public PlayerTagRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Add

    public int CreatePlayerTag(int player_id, int tag_id)
    {
        const string sql = @"
    INSERT OR IGNORE INTO player_tags (player_id, tag_id, created, updated)
    VALUES (@player_id, @tag_id, @created, @updated)
    RETURNING id";

        var assignedTagDTO = new PlayerTagDTO { player_id = player_id, tag_id = tag_id };
        SetCreateTimestamp(assignedTagDTO);

        return this.Connection.ExecuteScalar<int>(sql, assignedTagDTO);
    }

    #endregion

    #region Update

    public void UpdateVisibility(int player_id, int tag_id, TagVisibility visibility)
    {
        const string sql = "UPDATE player_tags SET visibility = @visibility WHERE player_id = @player_id AND tag_id = @tag_id";
        this.Connection.Execute(sql, new { visibility = (int)visibility, player_id, tag_id });
    }

    public void ClearVisibilityMatching(int tag_id, TagVisibility redundant)
    {
        const string sql = "UPDATE player_tags SET visibility = @inherit WHERE tag_id = @tag_id AND visibility = @redundant";
        this.Connection.Execute(sql, new { inherit = (int)TagVisibility.Inherit, tag_id, redundant = (int)redundant });
    }

    #endregion

    #region Delete

    public bool DeletePlayerTag(int tag_id)
    {
        const string sql = @"
        DELETE FROM player_tags
        WHERE tag_id = @tag_id";
        return this.Run(sql, new { tag_id }, $"delete tags with TagID {tag_id}");
    }

    public bool DeletePlayerTag(int player_id, int tag_id)
    {
        const string sql = "DELETE FROM player_tags WHERE player_id = @player_id AND tag_id = @tag_id";
        return this.Run(sql, new { player_id, tag_id }, $"delete tag with PlayerID {player_id} and TagID {tag_id}");
    }

    public bool DeletePlayerTagByPlayerId(int player_id)
    {
        const string sql = "DELETE FROM player_tags WHERE player_id = @player_id";
        return this.Run(sql, new { player_id }, $"delete tag with PlayerID {player_id}");
    }

    #endregion
}
