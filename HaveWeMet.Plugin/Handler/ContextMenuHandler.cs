using Dalamud.Game.Gui.ContextMenu;

namespace HaveWeMet;

public static class ContextMenuHandler
{
    #region Fields

    private const char PrefixChar = 'H';
    private const string NotMetFormat = "{0} (Not Yet)";
    private const string MetOnceFormat = "{0} (once)";
    private const string MetTimesFormat = "{0} ({1} times)";
    public static event SelectPlayerDelegate? OnSelectPlayer;

    #endregion

    #region Methods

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

    private static void OnMenuOpen(IMenuOpenedArgs menu_opened_args)
    {
        if (!menu_opened_args.IsValidPlayerMenu())
        {
            return;
        }

        if (ServiceContext.ConfigService.GetConfig().ShowOpenInHaveWeMet)
        {
            menu_opened_args.AddMenuItem(new MenuItem
            {
                PrefixChar = PrefixChar,
                Name = MenuLabel(menu_opened_args),
                OnClicked = OpenHaveWeMet
            });
        }
    }

    private static string MenuLabel(IMenuOpenedArgs menu_opened_args)
    {
        if (menu_opened_args.Target is not MenuTargetDefault target)
        {
            return Language.OpenHaveWeMet;
        }

        var player = ServiceContext.PlayerDataService.GetPlayer(target.TargetContentId, target.TargetName, target.TargetHomeWorld.RowId);
        if (player == null ||
            !TimesSeen.HasMet(player))
        {
            return string.Format(NotMetFormat, Language.OpenHaveWeMet);
        }

        return TimesSeen.Meetings(player) switch
        {
            0 => Language.OpenHaveWeMet,
            1 => string.Format(MetOnceFormat, Language.OpenHaveWeMet),
            var times => string.Format(MetTimesFormat, Language.OpenHaveWeMet, times),
        };
    }

    private static void OpenHaveWeMet(IMenuItemClickedArgs menu_item_clicked_args)
    {
        var selectedPlayer = menu_item_clicked_args.GetPlayer();
        if (selectedPlayer == null)
        {
            return;
        }

        var listFilter = ListFilterFor(menu_item_clicked_args.AddonName);
        Plugin.GameFramework.RunOnFrameworkThread(() =>
        {
            var currentPlayer = Plugin.ObjectCollection.GetPlayerByContentId(selectedPlayer.ContentId);
            if (currentPlayer != null)
            {
                OnSelectPlayer?.Invoke(currentPlayer, true, listFilter);
            }
            else
            {
                OnSelectPlayer?.Invoke(selectedPlayer, false, listFilter);
            }
        });
    }

    private static PlayerListFilter ListFilterFor(string? addon_name)
    {
        return addon_name switch
        {
            "_PartyList" or "PartyMemberList" => PlayerListFilter.CurrentParty,
            "FriendList" => PlayerListFilter.PlayersBySocialList,
            "LookingForGroupDetail" => PlayerListFilter.SelectedPartyFinder,
            _ => PlayerListFilter.AllPlayers,
        };
    }

    #endregion

    #region Nested Classes

    public delegate void SelectPlayerDelegate(PlayerData player, bool is_current, PlayerListFilter list_filter);

    #endregion
}
