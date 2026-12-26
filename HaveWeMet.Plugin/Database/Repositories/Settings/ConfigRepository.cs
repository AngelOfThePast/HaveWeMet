using System;
using System.Data;
using System.Linq;
using AutoMapper;
using Dapper;

namespace HaveWeMet;

public class ConfigRepository : RepositoryBase
{
    #region Constructors

    public ConfigRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Get

    public PluginConfig? GetPluginConfig()
    {
        try
        {
            const string sql = "SELECT * FROM configs";
            var configEntryDTOs = this.Connection.Query<ConfigEntryDTO>(sql).ToArray();
            return configEntryDTOs.Length == 0 ? null : ConfigMapper.ToModel(configEntryDTOs);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to get plugin configuration from the database.");
            return null;
        }
    }

    #endregion

    #region Update

    public bool UpdatePluginConfig(PluginConfig plugin_config)
    {
        var configEntryDTOs = ConfigMapper.ToDTOs(plugin_config);

        using var turn = SaveTurn.EnterScope();
        using var transaction = this.Connection.BeginTransaction();
        try
        {
            this.Execute("INSERT OR REPLACE INTO configs (key, value) VALUES (@key, @value)", configEntryDTOs, transaction);

            transaction.Commit();
            return true;
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to update config.", plugin_config);
            transaction.Rollback();
            return false;
        }
    }

    #endregion
}
