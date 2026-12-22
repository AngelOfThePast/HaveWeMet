using System;

namespace HaveWeMet;

public static class GuiController
{
    #region Fields

    private const string Name = "Have We Met";
    private static PluginConfig Config = null!;
    private static MainPresenter Presenter = null!;
    private static CombinedWindow? MainWindow;
    private static PlayerListWindow? ListWindow;
    private static PanelWindow? SidePanelWindow;
    private static bool IsCombinedView = true;

    #endregion

    #region Methods

    public static void Start()
    {
        Plugin.PluginLog.Verbose("Entering GuiController.Start()");

        Plugin.PluginLog.Verbose("Entering GuiController.Initialize()");
        ServiceContext.ConfigService.GetConfig().PanelType = PanelType.None;
        Config = ServiceContext.ConfigService.GetConfig();
        Presenter = new MainPresenter();
        ServiceContext.PlayerCacheService.OnCacheUpdated += Presenter.ClearCache;
        ServiceContext.PlayerTrackingService.OnPlayerSelected += OnPlayerSelected;
        CommandHandler.OnPlayerWindowToggled += OnPlayerWindowToggled;
        CommandHandler.OnCurrentPartyRequested += ShowCurrentParty;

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
            ServiceContext.PlayerTrackingService.OnPlayerSelected -= OnPlayerSelected;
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
        MainWindow = Presenter.MainWindow;
        Plugin.WindowManager.AddWindows(MainWindow);
    }

    private static void StartSeparateWindows()
    {
        Plugin.PluginLog.Verbose("Entering GuiController.StartSeparateWindows()");
        ListWindow = Presenter.ListWindow;
        SidePanelWindow = Presenter.SidePanelWindow;
        Plugin.WindowManager.AddWindows(ListWindow, SidePanelWindow);
    }

    private static void WindowConfigChanged()
    {
        Plugin.PluginLog.Verbose("Entering GuiController.WindowConfigChanged()");
        if (IsCombinedView && !Config.IsWindowCombined)
        {
            Plugin.PluginLog.Verbose("Entering GuiController.CloseCombinedWindow()");
            if (MainWindow != null)
            {
                Plugin.WindowManager.RemoveWindows(MainWindow);
            }

            StartSeparateWindows();
            IsCombinedView = false;
            SidePanelWindow!.IsOpen = true;
            ListWindow!.IsOpen = true;
        }
        else if (!IsCombinedView && Config.IsWindowCombined)
        {
            Plugin.PluginLog.Verbose("Entering GuiController.CloseSeparateWindows()");
            if (ListWindow != null && SidePanelWindow != null)
            {
                Plugin.WindowManager.RemoveWindows(ListWindow, SidePanelWindow);
            }

            StartCombinedWindow();
            IsCombinedView = true;
            MainWindow!.IsOpen = true;
        }

        MainWindow?.RefreshWindowConfig();
        ListWindow?.RefreshWindowConfig();
        SidePanelWindow?.ResetWindow();
    }

    private static void OnPlayerSelected(Player selected_player, PlayerListFilter list_filter)
    {
        Plugin.PluginLog.Verbose($"Entering GuiController.OnPlayerSelected(): {selected_player.Id}");
        Presenter.OpenPlayerInList(selected_player, list_filter);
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
        if (IsCombinedView && MainWindow != null)
        {
            MainWindow.IsOpen = true;
        }
        else if (ListWindow != null)
        {
            ListWindow.IsOpen = true;
        }
    }

    private static void OnPlayerWindowToggled()
    {
        Plugin.PluginLog.Verbose("Entering GuiController.OnPlayerWindowToggled()");
        if (IsCombinedView)
        {
            MainWindow?.Toggle();
        }
        else
        {
            ListWindow?.Toggle();
            SidePanelWindow?.Toggle();
        }
    }

    #endregion
}
