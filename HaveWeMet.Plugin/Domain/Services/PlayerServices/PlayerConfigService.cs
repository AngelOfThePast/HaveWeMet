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

    public static ResolvedSetting<T> ExtractProperty<T>(PlayerConfigSet player_config_set, Func<PlayerConfig, InheritableSetting<T>> property_selector)
    {
        return player_config_set.PlayerConfigType switch
        {
            PlayerConfigType.Default => new ResolvedSetting<T>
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
        return ServiceContext.CategoryService.GetSettingsConfigs(player.AssignedCategories.Select(c => c.Id));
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
                         .Select(i => ExtractPlayerProperty(defaultConfig, player.PlayerConfig, categoryConfigs, config => config.ListIcons[i]).PropertyValue)
                         .ToArray();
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
        var changedCategory = ServiceContext.CategoryService.GetCategory(category_id);
        if (changedCategory == null)
        {
            return;
        }

        if (changedCategory.PlayerConfig.Id == 0)
        {
            changedCategory.PlayerConfig.CategoryId = changedCategory.Id;
            config.Id = RepositoryContext.PlayerConfigRepository.CreatePlayerConfig(config);
        }
        else
        {
            config.Id = changedCategory.PlayerConfig.Id;
            RepositoryContext.PlayerConfigRepository.UpdatePlayerConfig(config);
        }

        changedCategory.PlayerConfig = config;
        ServiceContext.CategoryService.UpdateCategory(changedCategory);
        CategoryUpdated?.Invoke(changedCategory.Id);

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

        var changedPlayer = ServiceContext.PlayerDataService.GetPlayer(player_id);
        if (changedPlayer == null)
        {
            return;
        }

        if (changedPlayer.PlayerConfig.Id == 0)
        {
            config.PlayerId = player_id;
            RepositoryContext.PlayerConfigRepository.CreatePlayerConfig(config);
            config.Id = RepositoryContext.PlayerConfigRepository.GetIdByPlayerId(player_id) ?? 0;
        }
        else
        {
            config.Id = changedPlayer.PlayerConfig.Id;
            RepositoryContext.PlayerConfigRepository.UpdatePlayerConfig(config);
        }

        changedPlayer.PlayerConfig = config;
        ServiceContext.PlayerDataService.UpdatePlayer(changedPlayer);
    }

    public static void DeletePlayerConfigByCategoryId(int category_id)
    {
        RepositoryContext.PlayerConfigRepository.DeletePlayerConfigByCategoryId(category_id);
    }

    public static void ResetPlayerConfig(int player_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigService.ResetPlayerConfig(): {player_id}");
        if (ServiceContext.PlayerDataService.GetPlayer(player_id) == null)
        {
            return;
        }

        RestorePlayerDefaults(player_id);
    }

    public static void RestorePlayerDefaults(int player_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigService.RestorePlayerDefaults(): {player_id}");
        var restoredPlayer = ServiceContext.PlayerDataService.GetPlayer(player_id);
        if (restoredPlayer == null)
        {
            return;
        }

        if (restoredPlayer.PlayerConfig.Id != 0)
        {
            DeletePlayerConfig(player_id);
        }

        restoredPlayer.PlayerConfig = new PlayerConfig(PlayerConfigType.Player) { PlayerId = player_id, };
        ServiceContext.PlayerDataService.UpdatePlayer(restoredPlayer);
    }

    public static T GetInheritedValue<T>(PlayerConfigSet player_config_set, Func<PlayerConfig, InheritableSetting<T>> property_selector)
    {
        return GetInheritedProperty(player_config_set, property_selector).PropertyValue;
    }

    public static ResolvedSetting<T> GetInheritedProperty<T>(PlayerConfigSet player_config_set, Func<PlayerConfig, InheritableSetting<T>> property_selector)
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
        var configIds = players.Select(p => p.PlayerConfig.Id)
                               .Where(i => i != 0)
                               .ToList();
        foreach (var batch in configIds.Chunk(DeleteBatchSize))
        {
            RepositoryContext.PlayerConfigRepository.DeletePlayerConfigs(batch.ToList());
        }

        foreach (var restoredPlayer in players)
        {
            restoredPlayer.PlayerConfig = new PlayerConfig(PlayerConfigType.Player) { PlayerId = restoredPlayer.Id, };
            ServiceContext.PlayerCacheService.UpdatePlayer(restoredPlayer);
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

    private static bool PruneValue<T>(PlayerConfigSet player_config_set, Func<PlayerConfig, InheritableSetting<T>> property_selector, ref InheritableSetting<T> saved_setting)
    {
        if (saved_setting.InheritOverride != InheritOverride.Override)
        {
            return false;
        }

        if (!EqualityComparer<T>.Default.Equals(GetInheritedValue(player_config_set, property_selector), saved_setting.Value))
        {
            return false;
        }

        saved_setting.InheritOverride = InheritOverride.Inherit;
        return true;
    }

    private static ResolvedSetting<T> ExtractPlayerProperty<T>(PlayerConfig default_player_config, PlayerConfig player_player_config, List<PlayerConfig> category_player_configs, Func<PlayerConfig, InheritableSetting<T>> property_selector)
    {
        var playerSetting = property_selector(player_player_config);
        if (playerSetting.InheritOverride == InheritOverride.Override)
        {
            return new ResolvedSetting<T> { PlayerConfigType = PlayerConfigType.Player, PropertyValue = playerSetting.Value };
        }

        foreach (var categoryPlayerConfig in category_player_configs)
        {
            var categorySetting = property_selector(categoryPlayerConfig);
            if (categorySetting.InheritOverride == InheritOverride.Override)
            {
                return new ResolvedSetting<T> { PlayerConfigType = PlayerConfigType.Category, PropertyValue = categorySetting.Value, CategoryId = categoryPlayerConfig.CategoryId ?? 0 };
            }
        }

        return ExtractDefaultProperty(default_player_config, property_selector);
    }

    private static ResolvedSetting<T> ExtractCategoryProperty<T>(PlayerConfig default_player_config, PlayerConfig category_player_config, Func<PlayerConfig, InheritableSetting<T>> property_selector)
    {
        var categorySetting = property_selector(category_player_config);
        return categorySetting.InheritOverride == InheritOverride.Override ? new ResolvedSetting<T> { PlayerConfigType = PlayerConfigType.Category, PropertyValue = categorySetting.Value, CategoryId = category_player_config.CategoryId ?? 0 } : ExtractDefaultProperty(default_player_config, property_selector);
    }

    private static ResolvedSetting<T> ExtractDefaultProperty<T>(PlayerConfig default_player_config, Func<PlayerConfig, InheritableSetting<T>> property_selector)
    {
        return new() { PlayerConfigType = PlayerConfigType.Default, PropertyValue = property_selector(default_player_config).Value };
    }

    private static PlayerConfig GetDefaultConfig()
    {
        return ServiceContext.ConfigService.GetConfig().PlayerConfig;
    }

    #endregion
}
