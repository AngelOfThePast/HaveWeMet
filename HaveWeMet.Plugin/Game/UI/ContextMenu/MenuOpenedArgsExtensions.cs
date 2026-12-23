using Dalamud.Game.Gui.ContextMenu;

namespace HaveWeMet;

public static class MenuOpenedArgsExtensions
{
    #region Methods

    public static bool IsValidPlayerMenu(this IMenuOpenedArgs menu_opened_args, bool include_self = false)
    {
        if (!Plugin.PluginInterface.UiBuilder.ShouldModifyUi ||
            menu_opened_args.Target is not MenuTargetDefault clickedTarget)
        {
            return false;
        }

        switch (menu_opened_args.AddonName)
        {
            case null:
            case "LookingForGroup":
            case "LookingForGroupDetail":
            case "PartyMemberList":
            case "FriendList":
            case "FreeCompany":
            case "SocialList":
            case "ContactList":
            case "ChatLog":
            case "_PartyList":
            case "LinkShell":
            case "CrossWorldLinkshell":
            case "ContentMemberList":
            case "BeginnerChatList":
                if (clickedTarget.TargetName != string.Empty && Sheets.IsValidWorld(clickedTarget.TargetHomeWorld.RowId))
                {
                    if (!include_self && Plugin.PlayerState.IsLoaded)
                    {
                        if (clickedTarget.TargetName == Plugin.PlayerState.CharacterName &&
                            clickedTarget.TargetHomeWorld.RowId == Plugin.PlayerState.HomeWorld.RowId)
                        {
                            Plugin.PluginLog.Verbose("ContextMenu: Self context menu.");
                            return false;
                        }
                    }

                    return true;
                }

                return false;
        }

        return false;
    }

    #endregion
}
