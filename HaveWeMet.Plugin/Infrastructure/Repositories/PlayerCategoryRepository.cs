using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using AutoMapper;
using Dapper;
using FluentDapperLite.Repository;

namespace HaveWeMet;

public class PlayerCategoryRepository : BaseRepository
{
    #region Fields

    private const string SourceMatch = "category_id = @categoryId AND source_type = @sourceType AND source_id = @sourceId";

    #endregion

    #region Constructors

    public PlayerCategoryRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Methods

    public void AddSource(int player_id, int category_id, GroupSource source)
    {
        const string sql = @"
            INSERT OR IGNORE INTO player_group_sources (player_id, category_id, source_type, source_id, created)
            VALUES (@playerId, @categoryId, @sourceType, @sourceId, @created)";
        this.Connection.Execute(sql, SourceParameters(player_id, category_id, source));
    }

    public bool RemoveSourceAndCheckMembership(int player_id, int category_id, GroupSource source)
    {
        this.Connection.Execute($"DELETE FROM player_group_sources WHERE player_id = @playerId AND {SourceMatch}", SourceParameters(player_id, category_id, source));
        const string membershipSql = "SELECT EXISTS (SELECT 1 FROM player_group_sources WHERE player_id = @playerId AND category_id = @categoryId)";
        return this.Connection.ExecuteScalar<bool>(membershipSql, new { playerId = player_id, categoryId = category_id });
    }

    public void ConvertSourceToManual(int category_id, GroupSource source)
    {
        var parameters = SourceParameters(0, category_id, source);
        this.Connection.Execute($"UPDATE OR IGNORE player_group_sources SET source_type = {(int)GroupSourceType.Manual}, source_id = 0 WHERE {SourceMatch}", parameters);
        this.Connection.Execute($"DELETE FROM player_group_sources WHERE {SourceMatch}", parameters);
    }

    public List<int> GetPlayerIdsAddedBy(int category_id, GroupSource source)
    {
        var sql = $"SELECT player_id FROM player_group_sources WHERE {SourceMatch}";
        return this.Connection.Query<int>(sql, SourceParameters(0, category_id, source)).ToList();
    }

    public bool DeletePlayerCategoryByCategoryId(int category_id)
    {
        return this.TryDelete("DELETE FROM player_group_sources WHERE category_id = @categoryId", new { categoryId = category_id });
    }

    public bool DeletePlayerCategoryByPlayerId(int player_id)
    {
        return this.TryDelete("DELETE FROM player_group_sources WHERE player_id = @playerId", new { playerId = player_id });
    }

    private bool TryDelete(string sql, object parameters)
    {
        try
        {
            this.Connection.Execute(sql, parameters);
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to delete player group sources: {sql}");
            return false;
        }
    }

    private static object SourceParameters(int player_id, int category_id, GroupSource source)
    {
        return new
        {
            playerId = player_id,
            categoryId = category_id,
            sourceType = (int)source.Type,
            sourceId = source.SourceId,
            created = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds(),
        };
    }

    #endregion
}
