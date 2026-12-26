using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;
using Dapper;

namespace HaveWeMet;

public class PlayerGroupRepository : RepositoryBase
{
    #region Fields

    private const string SourceMatch = "category_id = @categoryId AND source_type = @sourceType AND source_id = @sourceId";

    #endregion

    #region Constructors

    public PlayerGroupRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Get

    public List<int> GetPlayerIdsAddedBy(int group_id, GroupSource source)
    {
        var sql = $"SELECT player_id FROM player_group_sources WHERE {SourceMatch}";
        return this.Connection.Query<int>(sql, SourceParameters(0, group_id, source)).ToList();
    }

    #endregion

    #region Add

    public void AddSource(int player_id, int group_id, GroupSource source)
    {
        const string sql = @"
            INSERT OR IGNORE INTO player_group_sources (player_id, category_id, source_type, source_id, created)
            VALUES (@playerId, @categoryId, @sourceType, @sourceId, @created)";
        this.Execute(sql, SourceParameters(player_id, group_id, source));
    }

    #endregion

    #region Update

    public void ConvertSourceToManual(int group_id, GroupSource source)
    {
        var parameters = SourceParameters(0, group_id, source);
        using var turn = SaveTurn.EnterScope();
        using var transaction = this.Connection.BeginTransaction();
        this.Execute($"UPDATE OR IGNORE player_group_sources SET source_type = {(int)GroupSourceType.Manual}, source_id = 0 WHERE {SourceMatch}", parameters, transaction);
        this.Execute($"DELETE FROM player_group_sources WHERE {SourceMatch}", parameters, transaction);
        transaction.Commit();
    }

    #endregion

    #region Delete

    public bool RemoveSourceAndCheckMembership(int player_id, int group_id, GroupSource source)
    {
        this.Execute($"DELETE FROM player_group_sources WHERE player_id = @playerId AND {SourceMatch}", SourceParameters(player_id, group_id, source));
        const string membershipSql = "SELECT EXISTS (SELECT 1 FROM player_group_sources WHERE player_id = @playerId AND category_id = @categoryId)";
        return this.ExecuteScalar<bool>(membershipSql, new { playerId = player_id, categoryId = group_id });
    }

    public bool DeletePlayerGroupsByGroupId(int group_id)
    {
        return this.Run("DELETE FROM player_group_sources WHERE category_id = @categoryId", new { categoryId = group_id }, $"delete the group links of group {group_id}");
    }

    #endregion

    #region Helpers

    private static object SourceParameters(int player_id, int group_id, GroupSource source)
    {
        return new
        {
            playerId = player_id,
            categoryId = group_id,
            sourceType = (int)source.Type,
            sourceId = source.SourceId,
            created = Clock.Now,
        };
    }

    #endregion
}
