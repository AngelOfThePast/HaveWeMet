using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using System.Threading;
using AutoMapper;
using Dapper;
using FluentDapperLite.Repository;

namespace HaveWeMet;

public abstract class RepositoryBase : BaseRepository
{
    #region Properties

    // Every repository shares one connection, and SQLite can't have two saves open on it at once: they would undo each other, or never reach the file.
    public static Lock SaveTurn { get; } = new();

    #endregion

    #region Constructors

    protected RepositoryBase(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Get

    protected List<T> Read<T>(string sql, object? parameters, string task)
    {
        try
        {
            return this.Connection.Query<T>(sql, parameters).ToList();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to {task}.");
            return [];
        }
    }

    protected List<TModel> ReadAs<TSaved, TModel>(string sql, object? parameters, string task)
    {
        return this.Read<TSaved>(sql, parameters, task).Select(s => this.Mapper.Map<TModel>(s))
                                                       .ToList();
    }

    protected T? ReadFirst<T>(string sql, object? parameters, string task)
    {
        try
        {
            return this.Connection.QueryFirstOrDefault<T>(sql, parameters);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to {task}.");
            return default;
        }
    }

    #endregion

    #region Add

    protected int Insert(string sql, object parameters, string task)
    {
        try
        {
            return this.ExecuteScalar<int>(sql, parameters);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to {task}.");
            return 0;
        }
    }

    #endregion

    #region Update

    protected bool Run(string sql, object parameters, string task)
    {
        try
        {
            this.Execute(sql, parameters);
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, $"Failed to {task}.");
            return false;
        }
    }

    protected new static void SetCreateTimestamp(DTO new_dto)
    {
        new_dto.created = Clock.Now;
        new_dto.updated = new_dto.created;
    }

    protected new static void SetUpdateTimestamp(DTO changed_dto) => changed_dto.updated = Clock.Now;

    protected int Execute(string sql, object? parameters = null, IDbTransaction? transaction = null)
    {
        lock (SaveTurn)
        {
            return this.Connection.Execute(sql, parameters, transaction);
        }
    }

    protected T? ExecuteScalar<T>(string sql, object? parameters = null, IDbTransaction? transaction = null)
    {
        lock (SaveTurn)
        {
            return this.Connection.ExecuteScalar<T>(sql, parameters, transaction);
        }
    }

    #endregion
}
