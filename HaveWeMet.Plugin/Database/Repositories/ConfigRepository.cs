using System;
using System.Data;
using System.Linq;
using AutoMapper;

using Dapper;
using FluentDapperLite.Repository;

namespace HaveWeMet;

public class ConfigRepository : BaseRepository
{
    #region Constructors

    public ConfigRepository(IDbConnection connection, IMapper mapper) : base(connection, mapper) { }

    #endregion

    #region Methods

    public PluginConfig? GetPluginConfig()
    {
        Plugin.PluginLog.Verbose("Entering ConfigRepository.GetPluginConfig()");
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

    public bool UpdatePluginConfig(PluginConfig plugin_config)
    {
        Plugin.PluginLog.Verbose("Entering ConfigRepository.UpdatePluginConfig()");
        var configEntryDTOs = ConfigMapper.ToDTOs(plugin_config);

        using var transaction = this.Connection.BeginTransaction();
        try
        {
            foreach (var changedSettingDTO in configEntryDTOs)
            {
                const string sql = "INSERT OR REPLACE INTO configs (key, value) VALUES (@key, @value)";
                this.Connection.Execute(sql, new { changedSettingDTO.key, changedSettingDTO.value }, transaction: transaction);
            }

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
