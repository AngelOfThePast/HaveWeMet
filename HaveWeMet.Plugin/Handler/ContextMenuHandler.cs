using Dalamud.Game.Gui.ContextMenu;
using HaveWeMet.Data;
using HaveWeMet.Domain;
using HaveWeMet.Extensions;
using HaveWeMet.Models;
using HaveWeMet.Resource;

namespace HaveWeMet.Handler;

public static class ContextMenuHandler
{
    private const char PrefixChar = 'P';
    public delegate void SelectPlayerDelegate(PlayerData player, bool isCurrent, PlayerListFilter listFilter);
    public static event SelectPlayerDelegate? OnSelectPlayer;

    public static void Start()
    {
        Plugin.ContextMenu.OnMenuOpened += OnMenuOpen;
    }

    public static void Restart()
    {
        Dispose();
        Start();
    }

    public static void Dispose()
    {
        Plugin.ContextMenu.OnMenuOpened -= OnMenuOpen;
    }

    private static void OnMenuOpen(IMenuOpenedArgs menuOpenedArgs)
    {
        if (!menuOpenedArgs.IsValidPlayerMenu())
            return;

        if (ServiceContext.ConfigService.GetConfig().ShowOpenInHaveWeMet)
        {
            menuOpenedArgs.AddMenuItem(new MenuItem
            {
                PrefixChar = PrefixChar,
                Name = Language.OpenHaveWeMet,
                OnClicked = OpenHaveWeMet
            });
        }
    }

    private static void OpenHaveWeMet(IMenuItemClickedArgs menuItemClickedArgs)
    {
        var selectedPlayer = menuItemClickedArgs.GetPlayer();
        if (selectedPlayer == null)
            return;

        var listFilter = ListFilterFor(menuItemClickedArgs.AddonName);
        Plugin.GameFramework.RunOnFrameworkThread(() =>
        {
            var currentPlayer = Plugin.ObjectCollection.GetPlayerByContentId(selectedPlayer.ContentId);
            if (currentPlayer != null)
                OnSelectPlayer?.Invoke(currentPlayer, true, listFilter);
            else
                OnSelectPlayer?.Invoke(selectedPlayer, false, listFilter);
        });
    }

    private static PlayerListFilter ListFilterFor(string? addonName) => addonName switch
    {
        "_PartyList" or "PartyMemberList" => PlayerListFilter.CurrentParty,
        "FriendList" => PlayerListFilter.FriendsList,
        "LookingForGroupDetail" => PlayerListFilter.SelectedPartyFinder,
        _ => PlayerListFilter.AllPlayers,
    };
}
