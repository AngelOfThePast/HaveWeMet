using System;
using System.Linq;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;
using HaveWeMet.Models.Structs;
using System.Collections.Generic;

namespace HaveWeMet.Domain;

public class PlayerConfigService
{
    #region Fields

    private const int DeleteBatchSize = 500;
    public static Action<int>? CategoryUpdated;

    #endregion

    #region Methods

    public static ExtractedProperty<T> ExtractProperty<T>(PlayerConfigSet playerConfigSet, Func<PlayerConfig, ConfigValue<T>> propertySelector)
    {
        return playerConfigSet.PlayerConfigType switch
        {
            PlayerConfigType.Default => new ExtractedProperty<T>
            {
                PlayerConfigType = PlayerConfigType.Default,
                PropertyValue = ExtractDefaultProperty(playerConfigSet.CurrentPlayerConfig, propertySelector).PropertyValue,
            },
            PlayerConfigType.Category => ExtractCategoryProperty(GetDefaultConfig(), playerConfigSet.CurrentPlayerConfig, propertySelector),
            PlayerConfigType.Player => ExtractPlayerProperty(GetDefaultConfig(), playerConfigSet.CurrentPlayerConfig, playerConfigSet.CategoryPlayerConfigs, propertySelector),
            _ => throw new ArgumentOutOfRangeException(nameof(playerConfigSet.PlayerConfigType), "Invalid player configuration type.")
        };
    }

    private static List<PlayerConfig> CategoryConfigs(Player player) =>
        ServiceContext.CategoryService.GetSettingsConfigs(player.AssignedCategories.Select(category => category.Id));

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

    public static void UpdateCategoryConfig(int categoryId, PlayerConfig config)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigService.UpdateConfig(): {categoryId}, {config.Id}");
        var category = ServiceContext.CategoryService.GetCategory(categoryId);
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

    public static void DeletePlayerConfig(int playerId) => RepositoryContext.PlayerConfigRepository.DeletePlayerConfigByPlayerId(playerId);

    public static void UpdateConfig(int playerId, PlayerConfig config)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigService.UpdateConfig(): {playerId}, {config.Id}");
        if (!config.HasOverrides())
        {
            RestorePlayerDefaults(playerId);
            return;
        }

        var player = ServiceContext.PlayerDataService.GetPlayer(playerId);
        if (player == null)
        {
            return;
        }

        if (player.PlayerConfig.Id == 0)
        {
            config.PlayerId = playerId;
            RepositoryContext.PlayerConfigRepository.CreatePlayerConfig(config);
            config.Id = RepositoryContext.PlayerConfigRepository.GetIdByPlayerId(playerId) ?? 0;
        }
        else
        {
            config.Id = player.PlayerConfig.Id;
            RepositoryContext.PlayerConfigRepository.UpdatePlayerConfig(config);
        }

        player.PlayerConfig = config;
        ServiceContext.PlayerDataService.UpdatePlayer(player);
    }

    public static void DeletePlayerConfigByCategoryId(int categoryId) => RepositoryContext.PlayerConfigRepository.DeletePlayerConfigByCategoryId(categoryId);

    public static void ResetPlayerConfig(int playerId)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigService.ResetPlayerConfig(): {playerId}");
        var player = ServiceContext.PlayerDataService.GetPlayer(playerId);
        if (player == null)
        {
            return;
        }

        RestorePlayerDefaults(playerId);
    }

    public static void RestorePlayerDefaults(int playerId)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerConfigService.RestorePlayerDefaults(): {playerId}");
        var player = ServiceContext.PlayerDataService.GetPlayer(playerId);
        if (player == null)
        {
            return;
        }

        if (player.PlayerConfig.Id != 0)
        {
            DeletePlayerConfig(playerId);
        }

        player.PlayerConfig = new PlayerConfig(PlayerConfigType.Player) { PlayerId = playerId, };
        ServiceContext.PlayerDataService.UpdatePlayer(player);
    }

    public static T GetInheritedValue<T>(PlayerConfigSet playerConfigSet, Func<PlayerConfig, ConfigValue<T>> propertySelector) =>
        GetInheritedProperty(playerConfigSet, propertySelector).PropertyValue;

    public static ExtractedProperty<T> GetInheritedProperty<T>(PlayerConfigSet playerConfigSet, Func<PlayerConfig, ConfigValue<T>> propertySelector)
    {
        if (playerConfigSet.PlayerConfigType == PlayerConfigType.Category)
        {
            return ExtractDefaultProperty(GetDefaultConfig(), propertySelector);
        }

        var blankPlayerConfig = new PlayerConfig(PlayerConfigType.Player);
        return ExtractPlayerProperty(GetDefaultConfig(), blankPlayerConfig, playerConfigSet.CategoryPlayerConfigs, propertySelector);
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

    private static bool PruneListIcons(PlayerConfigSet playerConfigSet, PlayerConfig config)
    {
        var changed = false;
        for (var index = 0; index < PlayerConfig.ListIconSlotCount; index++)
        {
            var slotIndex = index;
            changed |= PruneValue(playerConfigSet, x => x.ListIcons[slotIndex], ref config.ListIcons[slotIndex]);
        }

        return changed;
    }

    private static bool PruneValue<T>(PlayerConfigSet playerConfigSet, Func<PlayerConfig, ConfigValue<T>> propertySelector, ref ConfigValue<T> field)
    {
        if (field.InheritOverride != InheritOverride.Override)
        {
            return false;
        }

        if (!EqualityComparer<T>.Default.Equals(GetInheritedValue(playerConfigSet, propertySelector), field.Value))
        {
            return false;
        }

        field.InheritOverride = InheritOverride.Inherit;
        return true;
    }

    private static ExtractedProperty<T> ExtractPlayerProperty<T>(
        PlayerConfig defaultPlayerConfig,
        PlayerConfig playerPlayerConfig,
        List<PlayerConfig> categoryPlayerConfigs,
        Func<PlayerConfig, ConfigValue<T>> propertySelector)
    {
        var playerProperty = propertySelector(playerPlayerConfig);
        if (playerProperty.InheritOverride == InheritOverride.Override)
        {
            return new ExtractedProperty<T> { PlayerConfigType = PlayerConfigType.Player, PropertyValue = playerProperty.Value };
        }

        foreach (var categoryPlayerConfig in categoryPlayerConfigs)
        {
            var categoryProperty = propertySelector(categoryPlayerConfig);
            if (categoryProperty.InheritOverride == InheritOverride.Override)
            {
                return new ExtractedProperty<T> { PlayerConfigType = PlayerConfigType.Category, PropertyValue = categoryProperty.Value, CategoryId = categoryPlayerConfig.CategoryId ?? 0 };
            }
        }

        return ExtractDefaultProperty(defaultPlayerConfig, propertySelector);
    }

    private static ExtractedProperty<T> ExtractCategoryProperty<T>(
        PlayerConfig defaultPlayerConfig,
        PlayerConfig categoryPlayerConfig,
        Func<PlayerConfig, ConfigValue<T>> propertySelector)
    {
        var categoryProperty = propertySelector(categoryPlayerConfig);
        return categoryProperty.InheritOverride == InheritOverride.Override ? new ExtractedProperty<T> { PlayerConfigType = PlayerConfigType.Category, PropertyValue = categoryProperty.Value, CategoryId = categoryPlayerConfig.CategoryId ?? 0 } : ExtractDefaultProperty(defaultPlayerConfig, propertySelector);
    }

    private static ExtractedProperty<T> ExtractDefaultProperty<T>(PlayerConfig defaultPlayerConfig, Func<PlayerConfig, ConfigValue<T>> propertySelector) =>
        new() { PlayerConfigType = PlayerConfigType.Default, PropertyValue = propertySelector(defaultPlayerConfig).Value };

    private static PlayerConfig GetDefaultConfig() => ServiceContext.ConfigService.GetConfig().PlayerConfig;

    #endregion
}
