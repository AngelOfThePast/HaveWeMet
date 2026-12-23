using System.Collections.Generic;
using Dalamud.Game.Gui.ContextMenu;

namespace HaveWeMet;

public static class MenuOpenedArgsExtensions
{
    #region Properties

    private static HashSet<string?> PlayerMenuAddons { get; } =
    [
        null,
        "LookingForGroup",
        "LookingForGroupDetail",
        "PartyMemberList",
        "FriendList",
        "FreeCompany",
        "SocialList",
        "ContactList",
        "ChatLog",
        "_PartyList",
        "LinkShell",
        "CrossWorldLinkshell",
        "ContentMemberList",
        "BeginnerChatList",
    ];

    #endregion

    #region Answers

    public static bool IsValidPlayerMenu(this IMenuOpenedArgs opened_menu)
    {
        var isPlayerMenu = opened_menu.Target.GetType() == typeof(MenuTargetDefault) && PlayerMenuAddons.Contains(opened_menu.AddonName);
        if (!isPlayerMenu || !Plugin.PluginInterface.UiBuilder.ShouldModifyUi)
        {
            return false;
        }

        var target = (MenuTargetDefault)opened_menu.Target;
        var isYou = Plugin.PlayerState.IsLoaded && target.TargetName == Plugin.PlayerState.CharacterName && target.TargetHomeWorld.RowId == Plugin.PlayerState.HomeWorld.RowId;
        return !isYou && target.TargetName != string.Empty && Sheets.IsValidWorld(target.TargetHomeWorld.RowId);
    }

    #endregion
}
