using System;
using HaveWeMet.Domain;
using HaveWeMet.Windows;
using HaveWeMet.Models;
using HaveWeMet.Windows.Main.Presenters;
using HaveWeMet.Windows.Main.Views;

namespace HaveWeMet.Handler;

public static class GuiController
{
    #region Fields

    private const string Name = "Have We Met";
    private static PluginConfig Config = null!;
    private static MainPresenter Presenter = null!;
    private static Combined? CombinedView;
    private static PlayerList? PlayerListView;
    private static PanelView? PanelView;
    private static bool IsCombinedView = true;

    #endregion

    #region Methods

    public static void Start()
    {
        Plugin.PluginLog.Verbose("Entering GuiController.Start()");
        Initialize();
        Presenter.Settings.OnWindowConfigChanged += WindowConfigChanged;
        Presenter.Settings.OnPlayerConfigChanged += Presenter.ReloadPlayer;
        Presenter.Settings.OnPlayerConfigChanged += NameplateHandler.RefreshNameplates;
        Presenter.Settings.OnContextMenuUpdated += ContextMenuHandler.Restart;
        Config.IsWindowCombined = true;
        if (Config.IsWindowCombined)
        {
            StartCombinedWindow();
            IsCombinedView = true;
        }
        else
        {
            StartSeparateWindows();
            IsCombinedView = false;
        }

        Plugin.PartyFinderWatcher.ListingClosed += Presenter.RestoreListFilter;
        Plugin.PluginInterface.UiBuilder.OpenMainUi += OnPlayerWindowToggled;
        Plugin.PluginInterface.UiBuilder.OpenConfigUi += OpenSettings;
        Plugin.WindowManager.Enable();
    }

    public static void Dispose()
    {
        Plugin.PluginLog.Verbose("Entering GuiController.Dispose()");
        try
        {
            Plugin.PartyFinderWatcher.ListingClosed -= Presenter.RestoreListFilter;
            Plugin.PluginInterface.UiBuilder.OpenMainUi -= OnPlayerWindowToggled;
            Plugin.PluginInterface.UiBuilder.OpenConfigUi -= OpenSettings;
            CommandHandler.OnPlayerWindowToggled -= OnPlayerWindowToggled;
            CommandHandler.OnCurrentPartyRequested -= ShowCurrentParty;
            ServiceContext.PlayerProcessService.OnPlayerSelected -= OnPlayerSelected;
            Presenter.Settings.OnWindowConfigChanged -= WindowConfigChanged;
            Presenter.Settings.OnPlayerConfigChanged -= Presenter.ReloadPlayer;
            Presenter.Settings.OnPlayerConfigChanged -= NameplateHandler.RefreshNameplates;
            Presenter.Settings.OnContextMenuUpdated -= ContextMenuHandler.Restart;
            Presenter.Settings.Dispose();
        }
        catch (Exception)
        {
            Plugin.PluginLog.Warning("Failed to dispose GuiController.");
        }
    }

    private static void StartCombinedWindow()
    {
        Plugin.PluginLog.Verbose("Entering GuiController.StartCombinedWindow()");
        CombinedView = Presenter.Combined;
        Plugin.WindowManager.AddWindows(CombinedView);
    }

    private static void CloseCombinedWindow()
    {
        Plugin.PluginLog.Verbose("Entering GuiController.CloseCombinedWindow()");
        if (CombinedView == null)
        {
            return;
        }

        Plugin.WindowManager.RemoveWindows(CombinedView);
    }

    private static void StartSeparateWindows()
    {
        Plugin.PluginLog.Verbose("Entering GuiController.StartSeparateWindows()");
        PlayerListView = Presenter.PlayerList;
        PanelView = Presenter.PanelView;
        Plugin.WindowManager.AddWindows(PlayerListView, PanelView);
    }

    private static void CloseSeparateWindows()
    {
        Plugin.PluginLog.Verbose("Entering GuiController.CloseSeparateWindows()");
        if (PlayerListView == null || PanelView == null)
        {
            return;
        }

        Plugin.WindowManager.RemoveWindows(PlayerListView, PanelView);
    }

    private static void WindowConfigChanged()
    {
        Plugin.PluginLog.Verbose("Entering GuiController.WindowConfigChanged()");
        if (IsCombinedView && !Config.IsWindowCombined)
        {
            CloseCombinedWindow();
            StartSeparateWindows();
            IsCombinedView = false;
            PanelView!.IsOpen = true;
            PlayerListView!.IsOpen = true;
        }
        else if (!IsCombinedView && Config.IsWindowCombined)
        {
            CloseSeparateWindows();
            StartCombinedWindow();
            IsCombinedView = true;
            CombinedView!.IsOpen = true;
        }

        CombinedView?.RefreshWindowConfig();
        PlayerListView?.RefreshWindowConfig();
        PanelView?.ResetWindow();
    }

    private static void Initialize()
    {
        Plugin.PluginLog.Verbose("Entering GuiController.Initialize()");
        ServiceContext.ConfigService.GetConfig().PanelType = PanelType.None;
        Config = ServiceContext.ConfigService.GetConfig();
        Presenter = new MainPresenter();
        ServiceContext.PlayerCacheService.OnCacheUpdated += Presenter.ClearCache;
        ServiceContext.PlayerProcessService.OnPlayerSelected += OnPlayerSelected;
        CommandHandler.OnPlayerWindowToggled += OnPlayerWindowToggled;
        CommandHandler.OnCurrentPartyRequested += ShowCurrentParty;
    }

    private static void OnPlayerSelected(Player player, PlayerListFilter listFilter)
    {
        Plugin.PluginLog.Verbose($"Entering GuiController.OnPlayerSelected(): {player.Id}");
        Presenter.OpenPlayerInList(player, listFilter);
    }

    private static void OpenSettings()
    {
        Plugin.PluginLog.Verbose("Entering GuiController.OpenSettings()");
        OpenPlayerWindow();
        Presenter.ShowPanel(PanelType.Settings);
    }

    public static void ShowPartyFinderPlayers()
    {
        Presenter.ShowListingPlayers();
        OpenPlayerWindow();
    }

    private static void ShowCurrentParty()
    {
        Presenter.ShowCurrentParty();
        OpenPlayerWindow();
    }

    private static void OpenPlayerWindow()
    {
        if (IsCombinedView && CombinedView != null)
        {
            CombinedView.IsOpen = true;
        }
        else if (PlayerListView != null)
        {
            PlayerListView.IsOpen = true;
        }
    }

    private static void OnPlayerWindowToggled()
    {
        Plugin.PluginLog.Verbose("Entering GuiController.OnPlayerWindowToggled()");
        if (IsCombinedView)
        {
            CombinedView?.Toggle();
        }
        else
        {
            PlayerListView?.Toggle();
            PanelView?.Toggle();
        }
    }

    #endregion
}
