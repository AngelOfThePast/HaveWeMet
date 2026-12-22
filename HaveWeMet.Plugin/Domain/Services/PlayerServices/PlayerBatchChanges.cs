using System;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class PlayerBatchChanges
{
    #region Methods

    public static void Assign(IEnumerable<int> player_ids, IReadOnlyCollection<int> group_ids, IReadOnlyCollection<int> tag_ids, GroupSource group_source)
    {
        foreach (var playerId in player_ids)
        {
            if (group_ids.Count > 0)
            {
                PlayerCategoryService.AssignCategoriesToPlayer(playerId, group_ids.ToList(), group_source);
            }

            foreach (var tagId in tag_ids)
            {
                PlayerTagService.AssignTag(playerId, tagId);
            }
        }
    }

    public static void SetNameColor(IEnumerable<int> player_ids, uint color_id)
    {
        ChangeConfigs(player_ids, config =>
        {
            config.PlayerListNameColor.InheritOverride = InheritOverride.Override;
            config.PlayerListNameColor.Value = color_id;
        });
    }

    public static void SetListIcon(IEnumerable<int> player_ids, int slot_index, ListIconSlot slot)
    {
        ChangeConfigs(player_ids, config => config.ListIcons[slot_index] = new InheritableSetting<ListIconSlot>(InheritOverride.Override, slot));
    }

    public static void ChangeConfigs(IEnumerable<int> player_ids, Action<PlayerConfig> change)
    {
        foreach (var playerId in player_ids)
        {
            var changedPlayer = ServiceContext.PlayerDataService.GetPlayer(playerId);
            if (changedPlayer == null)
            {
                continue;
            }

            var config = changedPlayer.PlayerConfig;
            change(config);
            PlayerConfigService.UpdateConfig(playerId, config);
        }
    }

    #endregion
}
