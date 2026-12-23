using Dalamud.Game.Gui.ContextMenu;
using Dalamud.Utility;

namespace HaveWeMet;

public static class MenuItemClickedArgsExtensions
{
    #region Get

    public static PlayerData? GetPlayer(this IMenuItemClickedArgs clicked_item)
    {
        var clickedTarget = (MenuTargetDefault)clicked_item.Target;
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
