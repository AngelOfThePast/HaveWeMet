using System;
using System.Linq;
using System.Collections.Generic;

namespace HaveWeMet;

public static class PlayerConfigService
{
    #region Fields

    private const int DeleteBatchSize = 500;

    #endregion

    #region Get

    public static ResolvedSetting<T> ExtractProperty<T>(PlayerConfigSet player_config_set, Func<PlayerConfig, InheritableSetting<T>> property_selector)
    {
        return player_config_set.PlayerConfigType switch
        {
            PlayerConfigType.Default => ExtractDefaultProperty(player_config_set.CurrentPlayerConfig, property_selector),
            PlayerConfigType.Group => ExtractGroupProperty(player_config_set.CurrentPlayerConfig, property_selector),
            PlayerConfigType.Player => ExtractPlayerProperty(player_config_set.CurrentPlayerConfig, player_config_set.GroupPlayerConfigs, property_selector),
            _ => throw new ArgumentOutOfRangeException(nameof(player_config_set.PlayerConfigType), "Invalid player configuration type.")
        };
    }

    public static uint GetNameColor(Player player)
    {
        return ExtractPlayerProperty(player.PlayerConfig, GroupConfigs(player), c => c.PlayerListNameColor).PropertyValue;
    }

    public static ListIconSlot[] GetListIcons(Player player)
    {
        var groupConfigs = GroupConfigs(player);
        return Enumerable.Range(0, PlayerConfig.ListIconSlotCount)
                         .Select(i => ExtractPlayerProperty(player.PlayerConfig, groupConfigs, c => c.ListIcons[i]).PropertyValue)
                         .ToArray();
    }

    public static uint GetGroupColor(Group colored_group)
    {
        return ExtractGroupProperty(colored_group.PlayerConfig, c => c.PlayerListNameColor).PropertyValue;
    }

    public static T GetInheritedValue<T>(PlayerConfigSet player_config_set, Func<PlayerConfig, InheritableSetting<T>> property_selector)
    {
        return GetInheritedProperty(player_config_set, property_selector).PropertyValue;
    }

    public static ResolvedSetting<T> GetInheritedProperty<T>(PlayerConfigSet player_config_set, Func<PlayerConfig, InheritableSetting<T>> property_selector)
    {
        if (player_config_set.PlayerConfigType == PlayerConfigType.Group)
        {
            return ExtractDefaultProperty(GetDefaultConfig(), property_selector);
        }

        return ExtractPlayerProperty(new PlayerConfig(PlayerConfigType.Player), player_config_set.GroupPlayerConfigs, property_selector);
    }

    private static ResolvedSetting<T> ExtractPlayerProperty<T>(PlayerConfig player_player_config, List<PlayerConfig> group_player_configs, Func<PlayerConfig, InheritableSetting<T>> property_selector)
    {
        var playerSetting = property_selector(player_player_config);
        if (playerSetting.InheritOverride == InheritOverride.Override)
        {
            return new ResolvedSetting<T> { PlayerConfigType = PlayerConfigType.Player, PropertyValue = playerSetting.Value };
        }

        var overridingGroup = group_player_configs.FirstOrDefault(c => property_selector(c).InheritOverride == InheritOverride.Override);
        return overridingGroup == null ? ExtractDefaultProperty(GetDefaultConfig(), property_selector) : ExtractGroupProperty(overridingGroup, property_selector);
    }

    private static ResolvedSetting<T> ExtractGroupProperty<T>(PlayerConfig group_player_config, Func<PlayerConfig, InheritableSetting<T>> property_selector)
    {
        var groupSetting = property_selector(group_player_config);
        return groupSetting.InheritOverride == InheritOverride.Override
            ? new ResolvedSetting<T> { PlayerConfigType = PlayerConfigType.Group, PropertyValue = groupSetting.Value, GroupId = group_player_config.GroupId ?? 0 }
            : ExtractDefaultProperty(GetDefaultConfig(), property_selector);
    }

    private static ResolvedSetting<T> ExtractDefaultProperty<T>(PlayerConfig default_player_config, Func<PlayerConfig, InheritableSetting<T>> property_selector)
    {
        return new() { PlayerConfigType = PlayerConfigType.Default, PropertyValue = property_selector(default_player_config).Value };
    }

    private static PlayerConfig GetDefaultConfig() => ServiceContext.ConfigService.GetConfig().PlayerConfig;

    #endregion

    #region Update

    public static void UpdateGroupConfig(int group_id, PlayerConfig config)
    {
        var changedGroup = ServiceContext.GroupService.GetGroup(group_id);
        if (changedGroup == null)
        {
            return;
        }

        if (changedGroup.PlayerConfig.Id == 0)
        {
            changedGroup.PlayerConfig.GroupId = changedGroup.Id;
            config.Id = RepositoryContext.PlayerConfigRepository.CreatePlayerConfig(config);
        }
        else
        {
            config.Id = changedGroup.PlayerConfig.Id;
            RepositoryContext.PlayerConfigRepository.UpdatePlayerConfig(config);
        }

        changedGroup.PlayerConfig = config;
        ServiceContext.GroupService.UpdateGroup(changedGroup);
    }

    public static void UpdateConfig(int player_id, PlayerConfig config)
    {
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

    public static void RestorePlayerDefaults(int player_id)
    {
        var restoredPlayer = ServiceContext.PlayerDataService.GetPlayer(player_id);
        if (restoredPlayer == null)
        {
            return;
        }

        if (restoredPlayer.PlayerConfig.Id != 0)
        {
            RepositoryContext.PlayerConfigRepository.DeletePlayerConfigByPlayerId(player_id);
        }

        restoredPlayer.PlayerConfig = new PlayerConfig(PlayerConfigType.Player) { PlayerId = player_id };
        ServiceContext.PlayerDataService.UpdatePlayer(restoredPlayer);
    }

    #endregion

    #region Delete

    public static void DeletePlayerConfigByGroupId(int group_id) => RepositoryContext.PlayerConfigRepository.DeletePlayerConfigByGroupId(group_id);

    public static void PruneRedundantGroupOverrides()
    {
        foreach (var prunedGroup in ServiceContext.GroupService.GetGroups())
        {
            if (PruneConfig(PlayerConfigType.Group, prunedGroup.PlayerConfig, []))
            {
                UpdateGroupConfig(prunedGroup.Id, prunedGroup.PlayerConfig);
            }
        }
    }

    public static int PruneRedundantPlayerOverrides()
    {
        var playersWithOverrides = ServiceContext.PlayerDataService.GetAllPlayers().Where(p => p.PlayerConfig.HasOverrides());
        var prunedPlayers = playersWithOverrides.Where(p => PruneConfig(PlayerConfigType.Player, p.PlayerConfig, GroupConfigs(p)))
                                                .ToList();
        foreach (var customizedPlayer in prunedPlayers.Where(p => p.PlayerConfig.HasOverrides()))
        {
            UpdateConfig(customizedPlayer.Id, customizedPlayer.PlayerConfig);
        }

        RestorePlayersInBatch(prunedPlayers.Where(p => !p.PlayerConfig.HasOverrides()).ToList());
        return prunedPlayers.Count;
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
            restoredPlayer.PlayerConfig = new PlayerConfig(PlayerConfigType.Player) { PlayerId = restoredPlayer.Id };
            ServiceContext.PlayerCacheService.UpdatePlayer(restoredPlayer);
        }
    }

    private static bool PruneConfig(PlayerConfigType config_type, PlayerConfig config, List<PlayerConfig> group_configs)
    {
        var comparedConfigs = new PlayerConfigSet
        {
            PlayerConfigType = config_type,
            CurrentPlayerConfig = config,
            GroupPlayerConfigs = group_configs,
        };
        var isChanged = PruneValue(comparedConfigs, c => c.PlayerListNameColor, ref config.PlayerListNameColor);
        for (var i = 0; i < PlayerConfig.ListIconSlotCount; i++)
        {
            var slotIndex = i;
            isChanged |= PruneValue(comparedConfigs, c => c.ListIcons[slotIndex], ref config.ListIcons[slotIndex]);
        }

        return isChanged;
    }

    private static bool PruneValue<T>(PlayerConfigSet player_config_set, Func<PlayerConfig, InheritableSetting<T>> property_selector, ref InheritableSetting<T> saved_setting)
    {
        var isRedundant = saved_setting.InheritOverride == InheritOverride.Override &&
                          EqualityComparer<T>.Default.Equals(GetInheritedValue(player_config_set, property_selector), saved_setting.Value);
        if (isRedundant)
        {
            saved_setting.InheritOverride = InheritOverride.Inherit;
        }

        return isRedundant;
    }

    #endregion

    #region Helpers

    private static List<PlayerConfig> GroupConfigs(Player player)
    {
        return ServiceContext.GroupService.GetSettingsConfigs(player.AssignedGroups.Select(g => g.Id));
    }

    #endregion
}
