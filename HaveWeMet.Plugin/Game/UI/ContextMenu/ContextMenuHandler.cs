using System;
using Dalamud.Game.Gui.ContextMenu;

namespace HaveWeMet;

public static class ContextMenuHandler
{
    #region Fields

    private const char PrefixChar = 'H';

    #endregion

    #region Events

    public static event Action<PlayerData, bool, PlayerListFilter>? PlayerSelected;

    #endregion

    #region Start and Stop

    public static void Start() => Plugin.ContextMenu.OnMenuOpened += OnMenuOpen;

    public static void Dispose() => Plugin.ContextMenu.OnMenuOpened -= OnMenuOpen;

    #endregion

    #region Game Events

    private static void OnMenuOpen(IMenuOpenedArgs opened_menu)
    {
        if (ServiceContext.ConfigService.GetConfig().ShowOpenInHaveWeMet && opened_menu.IsValidPlayerMenu())
        {
            opened_menu.AddMenuItem(new MenuItem { PrefixChar = PrefixChar, Name = MenuLabel((MenuTargetDefault)opened_menu.Target), OnClicked = OpenHaveWeMet });
        }
    }

    private static string MenuLabel(MenuTargetDefault target)
    {
        var clickedPlayer = ServiceContext.PlayerDataService.GetPlayer(target.TargetContentId, target.TargetName, target.TargetHomeWorld.RowId);
        if (clickedPlayer == null || !TimesSeen.HasMet(clickedPlayer))
        {
            return string.Format(Language.ContextMenuNotMet, Language.OpenHaveWeMet);
        }

        return TimesSeen.Meetings(clickedPlayer) switch
        {
            0 => Language.OpenHaveWeMet,
            1 => string.Format(Language.ContextMenuMetOnce, Language.OpenHaveWeMet),
            var times => string.Format(Language.ContextMenuMetTimes, Language.OpenHaveWeMet, times),
        };
    }

    private static void OpenHaveWeMet(IMenuItemClickedArgs clicked_item)
    {
        var selectedPlayer = clicked_item.GetPlayer();
        if (selectedPlayer != null)
        {
            Plugin.GameFramework.RunOnFrameworkThread(() =>
            {
                var currentPlayer = Plugin.ObjectTable.GetPlayerByContentId(selectedPlayer.ContentId);
                PlayerSelected?.Invoke(currentPlayer ?? selectedPlayer, currentPlayer != null, FilterFor(clicked_item.AddonName));
            });
        }
    }

    private static PlayerListFilter FilterFor(string? addon_name)
    {
        return addon_name switch
        {
            "_PartyList" => PlayerListFilter.CurrentParty,
            "PartyMemberList" => PlayerListFilter.CurrentParty,
            "FriendList" => PlayerListFilter.PlayersBySocialList,
            "LookingForGroupDetail" => PlayerListFilter.SelectedPartyFinder,
            _ => PlayerListFilter.AllPlayers,
        };
    }

    #endregion
}
