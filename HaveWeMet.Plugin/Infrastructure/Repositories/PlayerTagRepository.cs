using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;

using Dapper;
using FluentDapperLite.Repository;

namespace HaveWeMet;

public class PlayerTagRepository : BaseRepository
{
    #region Constructors

    public PlayerTagRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Methods

    public bool DeletePlayerTag(int tag_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerTagRepository.DeletePlayerTag(): {tag_id}");
        try
        {
            const string sql = @"
            DELETE FROM player_tags
            WHERE tag_id = @tag_id";
            this.Connection.Execute(sql, new { tag_id = tag_id });
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to delete tags with TagID {tag_id}.");
            return false;
        }
    }

    public bool DeletePlayerTag(int player_id, int tag_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerTagRepository.DeletePlayerTag(): {player_id}, {tag_id}");
        try
        {
            const string sql = "DELETE FROM player_tags WHERE player_id = @player_id AND tag_id = @tag_id";
            this.Connection.Execute(sql, new { player_id = player_id, tag_id = tag_id });
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to delete tag with PlayerID {player_id} and TagID {tag_id}.");
            return false;
        }
    }

    public void UpdateVisibility(int player_id, int tag_id, TagVisibility visibility)
    {
        const string sql = "UPDATE player_tags SET visibility = @visibility WHERE player_id = @player_id AND tag_id = @tag_id";
        this.Connection.Execute(sql, new { visibility = (int)visibility, player_id = player_id, tag_id = tag_id });
    }

    public void ClearVisibilityMatching(int tag_id, TagVisibility redundant)
    {
        const string sql = "UPDATE player_tags SET visibility = @inherit WHERE tag_id = @tag_id AND visibility = @redundant";
        this.Connection.Execute(sql, new { inherit = (int)TagVisibility.Inherit, tag_id = tag_id, redundant = (int)redundant });
    }

    public int CreatePlayerTag(int player_id, int tag_id)
    {
        const string sql = @"
    INSERT OR IGNORE INTO player_tags (player_id, tag_id, created, updated)
    VALUES (@player_id, @tag_id, @created, @updated)
    RETURNING id";

        var playerTagDto = new PlayerTagDTO { player_id = player_id, tag_id = tag_id };
        SetCreateTimestamp(playerTagDto);

        var newId = this.Connection.ExecuteScalar<int>(sql, playerTagDto);
        return newId;
    }

    public bool DeletePlayerTagByPlayerId(int player_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerTagRepository.DeletePlayerTagByPlayerId(): {player_id}");
        try
        {
            const string sql = "DELETE FROM player_tags WHERE player_id = @player_id";
            this.Connection.Execute(sql, new { player_id = player_id });
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to delete tag with PlayerID {player_id}.");
            return false;
        }
    }

    public bool CreatePlayerTags(List<PlayerTag> player_tags)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerTagRepository.CreatePlayerTags(): {player_tags.Count}.");
        using var transaction = this.Connection.BeginTransaction();
        try
        {
            const string sql = @"
            INSERT OR IGNORE INTO player_tags (player_id, tag_id, created, updated)
            VALUES (@player_id, @tag_id, @created, @updated)";

            var playerTagDTOs = player_tags.Select(t => new PlayerTagDTO
            {
                player_id = t.PlayerId,
                tag_id = t.TagId,
                created = t.Created,
                updated = t.Updated,
            })
                                           .ToList();

            this.Connection.Execute(sql, playerTagDTOs, transaction);
            transaction.Commit();
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to create player tags.");
            transaction.Rollback();
            return false;
        }
    }

    #endregion
}
