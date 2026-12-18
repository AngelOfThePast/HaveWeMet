using System;
using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Models;
using HaveWeMet.Models.Structs;

namespace HaveWeMet.Domain;

public static class PlayerBatch
{
    #region Methods

    public static void Assign(IEnumerable<int> playerIds, IReadOnlyCollection<int> groupIds, IReadOnlyCollection<int> tagIds, GroupSource groupSource)
    {
        foreach (var playerId in playerIds)
        {
            if (groupIds.Count > 0)
            {
                PlayerCategoryService.AssignCategoriesToPlayer(playerId, groupIds.ToList(), groupSource);
            }

            foreach (var tagId in tagIds)
            {
                PlayerTagService.AssignTag(playerId, tagId);
            }
        }
    }

    public static void SetNameColor(IEnumerable<int> playerIds, uint colorId) =>
        ChangeConfigs(playerIds, config =>
        {
            config.PlayerListNameColor.InheritOverride = InheritOverride.Override;
            config.PlayerListNameColor.Value = colorId;
        });

    public static void SetListIcon(IEnumerable<int> playerIds, int slotIndex, ListIconSlot slot) =>
        ChangeConfigs(playerIds, config => config.ListIcons[slotIndex] = new ConfigValue<ListIconSlot>(InheritOverride.Override, slot));

    public static void ChangeConfigs(IEnumerable<int> playerIds, Action<PlayerConfig> change)
    {
        foreach (var playerId in playerIds)
        {
            var player = ServiceContext.PlayerDataService.GetPlayer(playerId);
            if (player == null)
            {
                continue;
            }

            var config = player.PlayerConfig;
            change(config);
            PlayerConfigService.UpdateConfig(playerId, config);
        }
    }

    #endregion
}
