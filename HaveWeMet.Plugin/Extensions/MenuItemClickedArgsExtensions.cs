using Dalamud.Game.Gui.ContextMenu;
using Dalamud.Utility;

namespace HaveWeMet;

public static class MenuItemClickedArgsExtensions
{
    #region Methods

    public static PlayerData? GetPlayer(this IMenuItemClickedArgs menu_opened_args)
    {
        if (menu_opened_args.Target is not MenuTargetDefault clickedTarget)
        {
            Plugin.PluginLog.Warning("ContextMenu: Invalid target");
            return null;
        }

        var playerName = clickedTarget.TargetName;
        var worldId = clickedTarget.TargetHomeWorld.RowId;
        var contentId = clickedTarget.TargetContentId;
        var objectId = clickedTarget.TargetObjectId;
        if (playerName.IsValidCharacterName() && Sheets.IsValidWorld(worldId) && contentId != 0 && objectId != 0)
        {
            return new PlayerData
            {
                Name = playerName,
                HomeWorld = worldId,
                ContentId = contentId,
                GameObjectId = objectId,
                CompanyTag = string.Empty,
            };
        }

        Plugin.PluginLog.Warning($"ContextMenu: Invalid player {playerName} {worldId} {contentId} {objectId}");
        return null;
    }

    #endregion
}
