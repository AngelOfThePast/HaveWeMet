using HaveWeMet.Infrastructure;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public class ConfigService
{
    #region Fields

    private PluginConfig PluginConfig = null!;

    #endregion

    #region Constructors

    public ConfigService()
    {
        ReloadCache();
    }

    #endregion

    #region Methods

    public void SaveConfig(IPluginConfig config)
    {
        Plugin.PluginLog.Verbose("Entering ConfigService.SaveConfig()");
        var updatedPluginConfig = (PluginConfig)config;

        Plugin.PluginLog.Verbose($"Saving config with playerConfig of type: {updatedPluginConfig.PlayerConfig.PlayerConfigType}");
        RepositoryContext.PlayerConfigRepository.UpdatePlayerConfig(updatedPluginConfig.PlayerConfig);
        if (RepositoryContext.ConfigRepository.UpdatePluginConfig(updatedPluginConfig))
        {
            PluginConfig = updatedPluginConfig;
        }
    }

    public PluginConfig GetConfig() =>
        PluginConfig;

    private void ReloadCache()
    {
        Plugin.PluginLog.Verbose("Entering ConfigService.ReloadCache()");
        var config = RepositoryContext.ConfigRepository.GetPluginConfig();
        if (config == null)
        {
            Plugin.PluginLog.Verbose("Creating default config.");
            PluginConfig = new PluginConfig();

            SaveConfig(PluginConfig);
            PluginConfig.PlayerConfig.Id = RepositoryContext.PlayerConfigRepository.CreatePlayerConfig(PluginConfig.PlayerConfig);
        }
        else
        {
            var playerConfig = RepositoryContext.PlayerConfigRepository.GetDefaultPlayerConfig();
            if (playerConfig == null)
            {
                Plugin.PluginLog.Verbose("Player config not found, creating default.");
                config.PlayerConfig.Id = RepositoryContext.PlayerConfigRepository.CreatePlayerConfig(config.PlayerConfig);
            }
            else
            {
                Plugin.PluginLog.Verbose($"Player config found with id {playerConfig.Id}.");
                config.PlayerConfig = playerConfig;
            }

            PluginConfig = config;
        }
    }

    #endregion
}
