using System;

namespace HaveWeMet;

public static class GuiController
{
    #region Properties

    private static MainPresenter Presenter { get; set; } = null!;

    #endregion

    #region Start and Stop

    public static void Start()
    {
        ServiceContext.ConfigService.GetConfig().PanelType = PanelType.None;
        Presenter = new MainPresenter();

        ServiceContext.PlayerCacheService.CacheUpdated += Presenter.PlayerListLoader.ClearCache;
        ServiceContext.PlayerTrackingService.PlayerSelected += OnPlayerSelected;
        CommandHandler.PlayerWindowToggled += OnPlayerWindowToggled;
        CommandHandler.CurrentPartyRequested += ShowCurrentParty;
        Presenter.Settings.OnWindowConfigChanged += Presenter.MainWindow.RefreshWindowConfig;
        Presenter.Settings.OnPlayerConfigChanged += Presenter.ReloadPlayer;
        Presenter.Settings.OnPlayerConfigChanged += NameplateHandler.RefreshNameplates;
        Plugin.PartyFinderWatcher.ListingClosed += Presenter.RestoreListFilter;
        Plugin.PluginInterface.UiBuilder.OpenMainUi += OnPlayerWindowToggled;
        Plugin.PluginInterface.UiBuilder.OpenConfigUi += OpenSettings;

        Plugin.WindowManager.AddWindow(Presenter.MainWindow);
        Plugin.WindowManager.Enable();
    }

    public static void Dispose()
    {
        try
        {
            ServiceContext.PlayerCacheService.CacheUpdated -= Presenter.PlayerListLoader.ClearCache;
            Plugin.PartyFinderWatcher.ListingClosed -= Presenter.RestoreListFilter;
            Plugin.PluginInterface.UiBuilder.OpenMainUi -= OnPlayerWindowToggled;
            Plugin.PluginInterface.UiBuilder.OpenConfigUi -= OpenSettings;
            CommandHandler.PlayerWindowToggled -= OnPlayerWindowToggled;
            CommandHandler.CurrentPartyRequested -= ShowCurrentParty;
            ServiceContext.PlayerTrackingService.PlayerSelected -= OnPlayerSelected;
            Presenter.Settings.OnWindowConfigChanged -= Presenter.MainWindow.RefreshWindowConfig;
            Presenter.Settings.OnPlayerConfigChanged -= Presenter.ReloadPlayer;
            Presenter.Settings.OnPlayerConfigChanged -= NameplateHandler.RefreshNameplates;
            Presenter.Settings.Dispose();
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to close the windows.");
        }
    }

    #endregion

    #region Actions

    private static void OnPlayerWindowToggled() => Presenter.MainWindow.Toggle();

    private static void OpenPlayerWindow() => Presenter.MainWindow.IsOpen = true;

    private static void OpenSettings()
    {
        OpenPlayerWindow();
        Presenter.ShowPanel(PanelType.Settings);
    }

    private static void OnPlayerSelected(Player selected_player, PlayerListFilter list_filter) => Presenter.OpenPlayerInList(selected_player, list_filter);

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

    #endregion
}
