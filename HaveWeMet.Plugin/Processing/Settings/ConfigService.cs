namespace HaveWeMet;

public class ConfigService
{
    #region Properties

    private PluginConfig Config { get; set; }

    #endregion

    #region Constructors

    public ConfigService()
    {
        var savedConfig = RepositoryContext.ConfigRepository.GetPluginConfig();
        this.Config = savedConfig ?? new PluginConfig();
        if (savedConfig == null)
        {
            Plugin.PluginLog.Verbose("Creating default config.");
            this.SaveConfig(this.Config);
        }

        var defaultPlayerConfig = savedConfig == null ? null : RepositoryContext.PlayerConfigRepository.GetDefaultPlayerConfig();
        if (defaultPlayerConfig == null)
        {
            Plugin.PluginLog.Verbose("Player config not found, creating default.");
            this.Config.PlayerConfig.Id = RepositoryContext.PlayerConfigRepository.CreatePlayerConfig(this.Config.PlayerConfig);
        }
        else
        {
            Plugin.PluginLog.Verbose($"Player config found with id {defaultPlayerConfig.Id}.");
            this.Config.PlayerConfig = defaultPlayerConfig;
        }
    }

    #endregion

    #region Get

    public PluginConfig GetConfig() => this.Config;

    #endregion

    #region Update

    public void SaveConfig(PluginConfig changed_config)
    {
        RepositoryContext.PlayerConfigRepository.UpdatePlayerConfig(changed_config.PlayerConfig);
        if (RepositoryContext.ConfigRepository.UpdatePluginConfig(changed_config))
        {
            this.Config = changed_config;
        }
    }

    #endregion
}
