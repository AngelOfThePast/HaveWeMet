using System;
using System.Linq;
using System.Collections.Generic;

namespace HaveWeMet;

public class PlayerConfigService
{
    #region Fields

    private const int DeleteBatchSize = 500;
    public static Action<int>? CategoryUpdated;

    #endregion

    #region Methods

    public static ExtractedProperty<T> ExtractProperty<T>(PlayerConfigSet player_config_set, Func<PlayerConfig, ConfigValue<T>> property_selector)
    {
        return player_config_set.PlayerConfigType switch
        {
            PlayerConfigType.Default => new ExtractedProperty<T>
            {
                PlayerConfigType = PlayerConfigType.Default,
                PropertyValue = ExtractDefaultProperty(player_config_set.CurrentPlayerConfig, property_selector).PropertyValue,
            },
            PlayerConfigType.Category => ExtractCategoryProperty(GetDefaultConfig(), player_config_set.CurrentPlayerConfig, property_selector),
            PlayerConfigType.Player => ExtractPlayerProperty(GetDefaultConfig(), player_config_set.CurrentPlayerConfig, player_config_set.CategoryPlayerConfigs, property_selector),
            _ => throw new ArgumentOutOfRangeException(nameof(player_config_set.PlayerConfigType), "Invalid player configuration type.")
        };
    }

    private static List<PlayerConfig> CategoryConfigs(Player player)
    {
        return ServiceContext.CategoryService.GetSettingsConfigs(player.AssignedCategories.Select(category => category.Id));
    }

    public static uint GetNameColor(Player player)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigService.GetNameColor(): {player.Name}");
        return ExtractPlayerProperty(
            GetDefaultConfig(),
            player.PlayerConfig,
            CategoryConfigs(player),
            x => x.PlayerListNameColor).PropertyValue;
    }

    public static ListIconSlot[] GetListIcons(Player player)
    {
        var defaultConfig = GetDefaultConfig();
        var categoryConfigs = CategoryConfigs(player);
        return Enumerable.Range(0, PlayerConfig.ListIconSlotCount)
            .Select(index => ExtractPlayerProperty(defaultConfig, player.PlayerConfig, categoryConfigs, config => config.ListIcons[index]).PropertyValue)
            .ToArray();
    }

    public static bool GetIsProximityAlertEnabled(Player player)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigService.GetIsProximityAlertEnabled(): {player.Name}");
        return ExtractPlayerProperty(
            GetDefaultConfig(),
            player.PlayerConfig,
            CategoryConfigs(player),
            x => x.AlertProximity).PropertyValue;
    }

    public static bool GetIsWorldTransferAlertEnabled(Player player)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigService.GetIsWorldTransferAlertEnabled(): {player.Name}");
        return ExtractPlayerProperty(
            GetDefaultConfig(),
            player.PlayerConfig,
            CategoryConfigs(player),
            x => x.AlertWorldTransfer).PropertyValue;
    }

    public static bool GetIsNameChangeAlertEnabled(Player player)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigService.GetIsNameChangeAlertEnabled(): {player.Name}");
        return ExtractPlayerProperty(
            GetDefaultConfig(),
            player.PlayerConfig,
            CategoryConfigs(player),
            x => x.AlertNameChange).PropertyValue;
    }

    public static bool GetNameplateShowInOverworld(Player player)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigService.GetNameplateShowInOverworld(): {player.Name}");
        return ExtractPlayerProperty(
            GetDefaultConfig(),
            player.PlayerConfig,
            CategoryConfigs(player),
            x => x.NameplateShowInOverworld).PropertyValue;
    }

    public static bool GetNameplateShowInContent(Player player)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigService.GetNameplateShowInContent(): {player.Name}");
        return ExtractPlayerProperty(
            GetDefaultConfig(),
            player.PlayerConfig,
            CategoryConfigs(player),
            x => x.NameplateShowInContent).PropertyValue;
    }

    public static bool GetNameplateShowInHighEndContent(Player player)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigService.GetNameplateShowInHighEndContent(): {player.Name}");
        return ExtractPlayerProperty(
            GetDefaultConfig(),
            player.PlayerConfig,
            CategoryConfigs(player),
            x => x.NameplateShowInHighEndContent).PropertyValue;
    }

    public static bool GetNameplateUseColor(Player player)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigService.GetNameplateColorShowColor(): {player.Name}");
        return ExtractPlayerProperty(
            GetDefaultConfig(),
            player.PlayerConfig,
            CategoryConfigs(player),
            x => x.NameplateUseColor).PropertyValue;
    }

    public static uint GetNameplateColor(Player player)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigService.GetNameplateColor(): {player.Name}");
        return ExtractPlayerProperty(
            GetDefaultConfig(),
            player.PlayerConfig,
            CategoryConfigs(player),
            x => x.NameplateColor).PropertyValue;
    }

    public static bool GetNameplateUseColorIfDead(Player player)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigService.GetNameplateUseColorIfDead(): {player.Name}");
        return ExtractPlayerProperty(
            GetDefaultConfig(),
            player.PlayerConfig,
            CategoryConfigs(player),
            x => x.NameplateUseColorIfDead).PropertyValue;
    }

    public static NameplateTitleType GetNameplateTitleType(Player player)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigService.GetNameplateTitleType(): {player.Name}");
        return ExtractPlayerProperty(
            GetDefaultConfig(),
            player.PlayerConfig,
            CategoryConfigs(player),
            x => x.NameplateTitleType).PropertyValue;
    }

    public static string GetNameplateCustomTitle(Player player)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigService.GetNameplateCustomTitle(): {player.Name}");
        return ExtractPlayerProperty(
            GetDefaultConfig(),
            player.PlayerConfig,
            CategoryConfigs(player),
            x => x.NameplateCustomTitle).PropertyValue;
    }

    public static uint GetCategoryColor(Category category)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigService.GetCategoryColor(): {category.Name}");
        return ExtractCategoryProperty(
            GetDefaultConfig(),
            category.PlayerConfig,
            x => x.PlayerListNameColor).PropertyValue;
    }

    public static void UpdateCategoryConfig(int category_id, PlayerConfig config)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigService.UpdateConfig(): {category_id}, {config.Id}");
        var category = ServiceContext.CategoryService.GetCategory(category_id);
        if (category == null)
        {
            return;
        }

        if (category.PlayerConfig.Id == 0)
        {
            category.PlayerConfig.CategoryId = category.Id;
            config.Id = RepositoryContext.PlayerConfigRepository.CreatePlayerConfig(config);
        }
        else
        {
            config.Id = category.PlayerConfig.Id;
            RepositoryContext.PlayerConfigRepository.UpdatePlayerConfig(config);
        }

        category.PlayerConfig = config;
        ServiceContext.CategoryService.UpdateCategory(category);
        CategoryUpdated?.Invoke(category.Id);

    }

    public static void DeletePlayerConfig(int player_id)
    {
        RepositoryContext.PlayerConfigRepository.DeletePlayerConfigByPlayerId(player_id);
    }

    public static void UpdateConfig(int player_id, PlayerConfig config)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigService.UpdateConfig(): {player_id}, {config.Id}");
        if (!config.HasOverrides())
        {
            RestorePlayerDefaults(player_id);
            return;
        }

        var player = ServiceContext.PlayerDataService.GetPlayer(player_id);
        if (player == null)
        {
            return;
        }

        if (player.PlayerConfig.Id == 0)
        {
            config.PlayerId = player_id;
            RepositoryContext.PlayerConfigRepository.CreatePlayerConfig(config);
            config.Id = RepositoryContext.PlayerConfigRepository.GetIdByPlayerId(player_id) ?? 0;
        }
        else
        {
            config.Id = player.PlayerConfig.Id;
            RepositoryContext.PlayerConfigRepository.UpdatePlayerConfig(config);
        }

        player.PlayerConfig = config;
        ServiceContext.PlayerDataService.UpdatePlayer(player);
    }

    public static void DeletePlayerConfigByCategoryId(int category_id)
    {
        RepositoryContext.PlayerConfigRepository.DeletePlayerConfigByCategoryId(category_id);
    }

    public static void ResetPlayerConfig(int player_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigService.ResetPlayerConfig(): {player_id}");
        var player = ServiceContext.PlayerDataService.GetPlayer(player_id);
        if (player == null)
        {
            return;
        }

        RestorePlayerDefaults(player_id);
    }

    public static void RestorePlayerDefaults(int player_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigService.RestorePlayerDefaults(): {player_id}");
        var player = ServiceContext.PlayerDataService.GetPlayer(player_id);
        if (player == null)
        {
            return;
        }

        if (player.PlayerConfig.Id != 0)
        {
            DeletePlayerConfig(player_id);
        }

        player.PlayerConfig = new PlayerConfig(PlayerConfigType.Player) { PlayerId = player_id, };
        ServiceContext.PlayerDataService.UpdatePlayer(player);
    }

    public static T GetInheritedValue<T>(PlayerConfigSet player_config_set, Func<PlayerConfig, ConfigValue<T>> property_selector)
    {
        return GetInheritedProperty(player_config_set, property_selector).PropertyValue;
    }

    public static ExtractedProperty<T> GetInheritedProperty<T>(PlayerConfigSet player_config_set, Func<PlayerConfig, ConfigValue<T>> property_selector)
    {
        if (player_config_set.PlayerConfigType == PlayerConfigType.Category)
        {
            return ExtractDefaultProperty(GetDefaultConfig(), property_selector);
        }

        var blankPlayerConfig = new PlayerConfig(PlayerConfigType.Player);
        return ExtractPlayerProperty(GetDefaultConfig(), blankPlayerConfig, player_config_set.CategoryPlayerConfigs, property_selector);
    }

    public static void PruneRedundantCategoryOverrides()
    {
        Plugin.PluginLog.Verbose("Entering PlayerConfigService.PruneRedundantCategoryOverrides()");
        foreach (var category in ServiceContext.CategoryService.GetCategories().ToList())
        {
            var config = category.PlayerConfig;
            var set = new PlayerConfigSet
            {
                PlayerConfigType = PlayerConfigType.Category,
                CurrentPlayerConfig = config,
                CategoryPlayerConfigs = [],
            };

            var changed = false;
            changed |= PruneValue(set, x => x.PlayerListNameColor, ref config.PlayerListNameColor);
            changed |= PruneListIcons(set, config);
            changed |= PruneValue(set, x => x.NameplateCustomTitle, ref config.NameplateCustomTitle);
            changed |= PruneValue(set, x => x.NameplateShowInOverworld, ref config.NameplateShowInOverworld);
            changed |= PruneValue(set, x => x.NameplateShowInContent, ref config.NameplateShowInContent);
            changed |= PruneValue(set, x => x.NameplateShowInHighEndContent, ref config.NameplateShowInHighEndContent);
            changed |= PruneValue(set, x => x.NameplateColor, ref config.NameplateColor);
            changed |= PruneValue(set, x => x.NameplateUseColor, ref config.NameplateUseColor);
            changed |= PruneValue(set, x => x.NameplateUseColorIfDead, ref config.NameplateUseColorIfDead);
            changed |= PruneValue(set, x => x.NameplateTitleType, ref config.NameplateTitleType);
            changed |= PruneValue(set, x => x.AlertNameChange, ref config.AlertNameChange);
            changed |= PruneValue(set, x => x.AlertWorldTransfer, ref config.AlertWorldTransfer);
            changed |= PruneValue(set, x => x.AlertProximity, ref config.AlertProximity);
            changed |= PruneValue(set, x => x.AlertFormatIncludeCategory, ref config.AlertFormatIncludeCategory);
            changed |= PruneValue(set, x => x.AlertFormatIncludeCustomTitle, ref config.AlertFormatIncludeCustomTitle);

            if (changed)
            {
                UpdateCategoryConfig(category.Id, config);
            }
        }
    }

    public static int PruneRedundantPlayerOverrides()
    {
        Plugin.PluginLog.Verbose("Entering PlayerConfigService.PruneRedundantPlayerOverrides()");
        var prunedPlayers = 0;
        var playersToRestore = new List<Player>();
        foreach (var player in ServiceContext.PlayerDataService.GetAllPlayers().ToList())
        {
            var config = player.PlayerConfig;
            if (!config.HasOverrides())
            {
                continue;
            }

            var set = new PlayerConfigSet
            {
                PlayerConfigType = PlayerConfigType.Player,
                CurrentPlayerConfig = config,
                CategoryPlayerConfigs = CategoryConfigs(player),
            };

            var changed = false;
            changed |= PruneValue(set, x => x.PlayerListNameColor, ref config.PlayerListNameColor);
            changed |= PruneListIcons(set, config);
            changed |= PruneValue(set, x => x.NameplateCustomTitle, ref config.NameplateCustomTitle);
            changed |= PruneValue(set, x => x.NameplateShowInOverworld, ref config.NameplateShowInOverworld);
            changed |= PruneValue(set, x => x.NameplateShowInContent, ref config.NameplateShowInContent);
            changed |= PruneValue(set, x => x.NameplateShowInHighEndContent, ref config.NameplateShowInHighEndContent);
            changed |= PruneValue(set, x => x.NameplateColor, ref config.NameplateColor);
            changed |= PruneValue(set, x => x.NameplateUseColor, ref config.NameplateUseColor);
            changed |= PruneValue(set, x => x.NameplateUseColorIfDead, ref config.NameplateUseColorIfDead);
            changed |= PruneValue(set, x => x.NameplateTitleType, ref config.NameplateTitleType);
            changed |= PruneValue(set, x => x.AlertNameChange, ref config.AlertNameChange);
            changed |= PruneValue(set, x => x.AlertWorldTransfer, ref config.AlertWorldTransfer);
            changed |= PruneValue(set, x => x.AlertProximity, ref config.AlertProximity);
            changed |= PruneValue(set, x => x.AlertFormatIncludeCategory, ref config.AlertFormatIncludeCategory);
            changed |= PruneValue(set, x => x.AlertFormatIncludeCustomTitle, ref config.AlertFormatIncludeCustomTitle);

            if (!changed)
            {
                continue;
            }

            prunedPlayers++;
            if (config.HasOverrides())
            {
                UpdateConfig(player.Id, config);
            }
            else
            {
                playersToRestore.Add(player);
            }
        }

        RestorePlayersInBatch(playersToRestore);
        return prunedPlayers;
    }

    private static void RestorePlayersInBatch(List<Player> players)
    {
        var configIds = players.Select(player => player.PlayerConfig.Id).Where(id => id != 0).ToList();
        foreach (var batch in configIds.Chunk(DeleteBatchSize))
        {
            RepositoryContext.PlayerConfigRepository.DeletePlayerConfigs(batch.ToList());
        }

        foreach (var player in players)
        {
            player.PlayerConfig = new PlayerConfig(PlayerConfigType.Player) { PlayerId = player.Id, };
            ServiceContext.PlayerCacheService.UpdatePlayer(player);
        }
    }

    private static bool PruneListIcons(PlayerConfigSet player_config_set, PlayerConfig config)
    {
        var changed = false;
        for (var index = 0; index < PlayerConfig.ListIconSlotCount; index++)
        {
            var slotIndex = index;
            changed |= PruneValue(player_config_set, x => x.ListIcons[slotIndex], ref config.ListIcons[slotIndex]);
        }

        return changed;
    }

    private static bool PruneValue<T>(PlayerConfigSet player_config_set, Func<PlayerConfig, ConfigValue<T>> property_selector, ref ConfigValue<T> field)
    {
        if (field.InheritOverride != InheritOverride.Override)
        {
            return false;
        }

        if (!EqualityComparer<T>.Default.Equals(GetInheritedValue(player_config_set, property_selector), field.Value))
        {
            return false;
        }

        field.InheritOverride = InheritOverride.Inherit;
        return true;
    }

    private static ExtractedProperty<T> ExtractPlayerProperty<T>(
        PlayerConfig default_player_config,
        PlayerConfig player_player_config,
        List<PlayerConfig> category_player_configs,
        Func<PlayerConfig, ConfigValue<T>> property_selector)
    {
        var playerProperty = property_selector(player_player_config);
        if (playerProperty.InheritOverride == InheritOverride.Override)
        {
            return new ExtractedProperty<T> { PlayerConfigType = PlayerConfigType.Player, PropertyValue = playerProperty.Value };
        }

        foreach (var categoryPlayerConfig in category_player_configs)
        {
            var categoryProperty = property_selector(categoryPlayerConfig);
            if (categoryProperty.InheritOverride == InheritOverride.Override)
            {
                return new ExtractedProperty<T> { PlayerConfigType = PlayerConfigType.Category, PropertyValue = categoryProperty.Value, CategoryId = categoryPlayerConfig.CategoryId ?? 0 };
            }
        }

        return ExtractDefaultProperty(default_player_config, property_selector);
    }

    private static ExtractedProperty<T> ExtractCategoryProperty<T>(
        PlayerConfig default_player_config,
        PlayerConfig category_player_config,
        Func<PlayerConfig, ConfigValue<T>> property_selector)
    {
        var categoryProperty = property_selector(category_player_config);
        return categoryProperty.InheritOverride == InheritOverride.Override ? new ExtractedProperty<T> { PlayerConfigType = PlayerConfigType.Category, PropertyValue = categoryProperty.Value, CategoryId = category_player_config.CategoryId ?? 0 } : ExtractDefaultProperty(default_player_config, property_selector);
    }

    private static ExtractedProperty<T> ExtractDefaultProperty<T>(PlayerConfig default_player_config, Func<PlayerConfig, ConfigValue<T>> property_selector)
    {
        return new() { PlayerConfigType = PlayerConfigType.Default, PropertyValue = property_selector(default_player_config).Value };
    }

    private static PlayerConfig GetDefaultConfig()
    {
        return ServiceContext.ConfigService.GetConfig().PlayerConfig;
    }

    #endregion
}
