using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;
using Dapper;
using FluentDapperLite.Repository;
using HaveWeMet.Models;

namespace HaveWeMet.Infrastructure;

public class PlayerCategoryRepository : BaseRepository
{
    #region Fields

    private const string SourceMatch = "category_id = @categoryId AND source_type = @sourceType AND source_id = @sourceId";

    #endregion

    #region Constructors

    public PlayerCategoryRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Methods

    public void AddSource(int playerId, int categoryId, GroupSource source)
    {
        const string sql = @"
            INSERT OR IGNORE INTO player_group_sources (player_id, category_id, source_type, source_id, created)
            VALUES (@playerId, @categoryId, @sourceType, @sourceId, @created)";
        Connection.Execute(sql, SourceParameters(playerId, categoryId, source));
    }

    public bool RemoveSourceAndCheckMembership(int playerId, int categoryId, GroupSource source)
    {
        Connection.Execute($"DELETE FROM player_group_sources WHERE player_id = @playerId AND {SourceMatch}", SourceParameters(playerId, categoryId, source));
        const string membershipSql = "SELECT EXISTS (SELECT 1 FROM player_group_sources WHERE player_id = @playerId AND category_id = @categoryId)";
        return Connection.ExecuteScalar<bool>(membershipSql, new { playerId, categoryId });
    }

    public void ConvertSourceToManual(int categoryId, GroupSource source)
    {
        var parameters = SourceParameters(0, categoryId, source);
        Connection.Execute($"UPDATE OR IGNORE player_group_sources SET source_type = {(int)GroupSourceType.Manual}, source_id = 0 WHERE {SourceMatch}", parameters);
        Connection.Execute($"DELETE FROM player_group_sources WHERE {SourceMatch}", parameters);
    }

    public List<int> GetPlayerIdsAddedBy(int categoryId, GroupSource source)
    {
        var sql = $"SELECT player_id FROM player_group_sources WHERE {SourceMatch}";
        return Connection.Query<int>(sql, SourceParameters(0, categoryId, source)).ToList();
    }

    public bool DeletePlayerCategoryByCategoryId(int categoryId) =>
        TryDelete("DELETE FROM player_group_sources WHERE category_id = @categoryId", new { categoryId });

    public bool DeletePlayerCategoryByPlayerId(int playerId) =>
        TryDelete("DELETE FROM player_group_sources WHERE player_id = @playerId", new { playerId });

    private bool TryDelete(string sql, object parameters)
    {
        try
        {
            Connection.Execute(sql, parameters);
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to delete player group sources: {sql}");
            return false;
        }
    }

    private static object SourceParameters(int playerId, int categoryId, GroupSource source) => new
    {
        playerId,
        categoryId,
        sourceType = (int)source.Type,
        sourceId = source.SourceId,
        created = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
    };

    #endregion
}
