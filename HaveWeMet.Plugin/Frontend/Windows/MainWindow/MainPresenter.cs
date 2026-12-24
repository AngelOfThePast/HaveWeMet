using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HaveWeMet;

public class MainPresenter : IMainPresenter
{
    #region Properties

    private PluginConfig Config { get; }
    private int SelectedPlayerId { get; set; }
    private PlayerPage PlayerPage { get; }
    private EncounterPage EncounterPage { get; }
    private SessionPage SessionPage { get; }
    private Dictionary<MainListMode, OpenItem> OpenItems { get; } = [];
    private bool IsPlayerFromEncounter { get; set; }
    private bool IsEncounterFromPlayer { get; set; }
    private bool IsEncounterFromSession { get; set; }
    private PlayerListFilter FilterBeforeListing { get; set; } = PlayerListFilter.AllPlayers;
    private static PlayerListState EveryPlayer { get; } = new(PlayerListFilter.AllPlayers, string.Empty);
    private PlayerListState ListLeftByPlayer { get; set; } = EveryPlayer;
    private MainListMode LastEncounterMode { get; set; } = MainListMode.Encounters;

    public PlayerView? SelectedPlayer { get; private set; }

    public bool IsPlayerLoading { get; private set; }

    public SettingsPage Settings { get; }

    public PlayerListLoader PlayerListLoader { get; }

    public CombinedWindow MainWindow { get; }

    public bool CanReturnToPlayer => this.IsEncounterFromPlayer &&
                                     this.SelectedPlayer != null;

    public bool CanReturnToEncounter => this.IsPlayerFromEncounter;

    public bool IsRunGroupOpen => this.EncounterPage.IsRunGroupOpen;

    public long SelectedSessionStarted { get; private set; }

    public bool CanReturnToSession => this.IsEncounterFromSession &&
                                      this.SelectedSessionStarted != 0 &&
                                      this.Config.PanelType == PanelType.Encounter;

    public int SelectedEncounterId { get; private set; }

    public int SelectedEventId => this.EncounterPage.OpenedEventId;

    #endregion

    #region Constructors

    public MainPresenter()
    {
        this.Config = ServiceContext.ConfigService.GetConfig();

        this.PlayerListLoader = new PlayerListLoader(this.Config);
        this.PlayerPage = new PlayerPage(this);
        this.EncounterPage = new EncounterPage(this);
        this.SessionPage = new SessionPage(this);
        this.Settings = new SettingsPage();
        var detailsPane = new DetailsPane(this.PlayerPage, this.EncounterPage, this.SessionPage, this.Settings);

        this.MainWindow = new CombinedWindow("Have We Met##Combined", this.Config, detailsPane, this)
        {
            IsOpen = this.Config.PreserveMainWindowState,
        };
    }

    #endregion

    #region Actions

    public void SelectPlayer(Player selected_player)
    {
        this.IsPlayerLoading = true;

        this.SetListMode(ListModeFor(selected_player.IsYourCharacter));
        this.IsPlayerFromEncounter = false;
        this.SelectedPlayerId = selected_player.Id;
        this.SelectedEncounterId = 0;
        this.PlayerPage.ShowFirstTab();

        Task.Run(() => this.LoadPlayer(selected_player));
    }

    public void OpenPlayer(Player player_to_open)
    {
        this.SelectPlayer(player_to_open);
        this.ShowPanel(PanelType.Player);
    }

    public void OpenPlayerInList(Player player_to_open, PlayerListFilter list_filter)
    {
        this.SelectPlayer(player_to_open);
        this.ShowPlayerListFilter(list_filter);
        this.PlayerListLoader.ScrollTo(player_to_open);
        this.ShowPanel(PanelType.Player);
    }

    public void OpenPlayerFromEncounter(Player player_to_open)
    {
        this.OpenPlayer(player_to_open);
        this.IsPlayerFromEncounter = true;
    }

    public void ClosePlayer()
    {
        this.SelectedPlayer = null;
        this.SelectedPlayerId = 0;
        this.IsPlayerLoading = false;
        this.IsEncounterFromPlayer = false;
        this.IsPlayerFromEncounter = false;
        this.Config.PanelType = PanelType.None;
    }

    public void OpenEncounter(int encounter_id)
    {
        this.IsEncounterFromPlayer = false;
        this.IsEncounterFromSession = false;
        this.IsPlayerFromEncounter = false;
        this.ShowEncounter(encounter_id);
    }

    public void OpenEncounterFromPlayer(int encounter_id)
    {
        var hasPlayer = this.SelectedPlayer != null;
        this.RememberPlayerList();
        this.ShowEncounter(encounter_id);
        this.IsEncounterFromPlayer = hasPlayer;
        this.IsEncounterFromSession = false;
    }

    public void OpenEncounterFromSession(int encounter_id)
    {
        this.ShowEncounter(encounter_id);
        this.IsEncounterFromPlayer = false;
        this.IsPlayerFromEncounter = false;
        this.IsEncounterFromSession = true;
    }

    private void ShowEncounter(int encounter_id)
    {
        this.LastEncounterMode = ListModeForEncounter(encounter_id);
        this.SetListMode(this.LastEncounterMode);
        this.SelectedEncounterId = encounter_id;
        this.EncounterPage.Open(encounter_id);
        this.ShowPanel(PanelType.Encounter);
    }

    public void ShowEncounterInPlace(int encounter_id)
    {
        this.SelectedEncounterId = encounter_id;
        this.EncounterPage.Open(encounter_id);
    }

    public void CloseEncounter()
    {
        this.SelectedEncounterId = 0;
        this.IsEncounterFromPlayer = false;
        this.IsPlayerFromEncounter = false;
        this.EncounterPage.Close();
        this.HidePanel();
    }

    public void OpenRunGroup(RunGroup run_group)
    {
        this.OpenEncounter(run_group.Latest.EncounterId);
        this.EncounterPage.OpenRunGroup(run_group);
    }

    public void OpenRunGroupFromPlayer(RunGroup run_group)
    {
        this.OpenEncounterFromPlayer(run_group.Latest.EncounterId);
        this.EncounterPage.OpenRunGroup(run_group);
    }

    public void ShowRunGroupInPlace(RunGroup run_group)
    {
        this.SelectedEncounterId = run_group.Latest.EncounterId;
        this.EncounterPage.OpenRunGroup(run_group);
    }

    public void OpenEvent(EncounterEvent encounter_event)
    {
        this.OpenEncounter(encounter_event.EncounterId);
        this.EncounterPage.OpenEvent(encounter_event);
    }

    public void OpenEventFromPlayer(EncounterEvent encounter_event)
    {
        this.OpenEncounterFromPlayer(encounter_event.EncounterId);
        this.EncounterPage.OpenEvent(encounter_event);
    }

    public void OpenSession(long started)
    {
        this.SelectedSessionStarted = started;
        this.SelectedEncounterId = 0;
        this.IsEncounterFromSession = false;
        this.IsEncounterFromPlayer = false;
        this.IsPlayerFromEncounter = false;
        this.LastEncounterMode = MainListMode.Overworld;
        this.SetListMode(MainListMode.Overworld);
        this.SessionPage.Open(started);
        this.ShowPanel(PanelType.Session);
    }

    public void CloseSession()
    {
        this.SelectedSessionStarted = 0;
        this.SessionPage.Close();
        this.HidePanel();
    }

    public void ReturnToPlayer()
    {
        this.SetListMode(ListModeFor(this.SelectedPlayer?.IsYourCharacter == true), this.ListLeftByPlayer);
        this.SelectedEncounterId = 0;
        this.IsPlayerFromEncounter = true;
        this.ShowPanel(PanelType.Player);
    }

    public void ReturnToEncounter()
    {
        if (this.IsPlayerFromEncounter)
        {
            var hasPlayer = this.SelectedPlayer != null;
            this.RememberPlayerList();
            this.SetListMode(this.LastEncounterMode);
            this.RestoreOpenItem(this.LastEncounterMode);
            this.IsEncounterFromPlayer = hasPlayer;
            this.IsPlayerFromEncounter = hasPlayer;
        }
    }

    public void ReturnToSession()
    {
        if (this.CanReturnToSession)
        {
            this.OpenSession(this.SelectedSessionStarted);
        }
    }

    public void RememberOpenItem()
    {
        if (this.Config.PanelType == PanelType.Settings)
        {
            return;
        }

        var currentItem = this.CurrentOpenItem();
        if (currentItem == null)
        {
            this.OpenItems.Remove(this.Config.MainListMode);
        }
        else if (BelongsTo(currentItem, this.Config.MainListMode))
        {
            this.OpenItems[this.Config.MainListMode] = currentItem;
        }
    }

    public void RestoreOpenItem(MainListMode mode)
    {
        if (!this.OpenItems.TryGetValue(mode, out var rememberedItem) || !BelongsTo(rememberedItem, mode))
        {
            this.HidePanel();
            return;
        }

        var runGroup = rememberedItem.IsRunGroup ? RunGroups.Find(rememberedItem.EncounterId) : null;
        var playerToOpen = rememberedItem.PlayerId != 0 ? ServiceContext.PlayerCacheService.GetPlayer(rememberedItem.PlayerId) : null;
        var hasEncounter = rememberedItem.EncounterId != 0 && PlayerEncounterService.GetEncounter(rememberedItem.EncounterId) != null;
        if (rememberedItem.SessionStarted != 0)
        {
            this.OpenSession(rememberedItem.SessionStarted);
        }
        else if (rememberedItem.Event != null && hasEncounter)
        {
            this.OpenEvent(rememberedItem.Event);
        }
        else if (runGroup != null)
        {
            this.OpenRunGroup(runGroup);
        }
        else if (hasEncounter)
        {
            this.OpenEncounter(rememberedItem.EncounterId);
        }
        else if (playerToOpen != null)
        {
            this.OpenPlayer(playerToOpen);
        }
        else
        {
            this.HidePanel();
            return;
        }

        rememberedItem.Tabs.Select(rememberedItem.TabIndex);
    }

    private OpenItem? CurrentOpenItem()
    {
        return this.Config.PanelType switch
        {
            PanelType.Player when this.SelectedPlayerId != 0 => ItemOn(this.PlayerPage.PlayerTabs, player_id: this.SelectedPlayerId),
            PanelType.Encounter when this.SelectedEncounterId != 0 => ItemOn(this.EncounterPage.Tabs, encounter_id: this.SelectedEncounterId, open_event: this.EncounterPage.CurrentEvent, is_run_group: this.IsRunGroupOpen),
            PanelType.Session when this.SelectedSessionStarted != 0 => ItemOn(this.SessionPage.Tabs, session_started: this.SelectedSessionStarted),
            _ => null,
        };
    }

    private static OpenItem ItemOn(TabSelector tabs, int player_id = 0, int encounter_id = 0, EncounterEvent? open_event = null, long session_started = 0, bool is_run_group = false)
    {
        return new(player_id, encounter_id, open_event, session_started, tabs, tabs.CurrentIndex, is_run_group);
    }

    private static bool BelongsTo(OpenItem open_item, MainListMode mode)
    {
        if (open_item.SessionStarted != 0)
        {
            return mode == MainListMode.Overworld;
        }

        if (open_item.EncounterId != 0)
        {
            return ListModeForEncounter(open_item.EncounterId) == mode;
        }

        var openPlayer = ServiceContext.PlayerCacheService.GetPlayer(open_item.PlayerId);
        return openPlayer != null && ListModeFor(openPlayer.IsYourCharacter) == mode;
    }

    public void ShowPanel(PanelType panel_type) => this.MainWindow.ShowPanel(panel_type);

    public void HidePanel() => this.MainWindow.HidePanel();

    public void OpenConfig(ConfigMenuOption config_menu_option)
    {
        this.Settings.Select(config_menu_option);
        this.ShowPanel(PanelType.Settings);
    }

    public void OpenBatchDelete(DeletionType wanted_deletion)
    {
        this.Settings.ShowBatchDelete(wanted_deletion);
        this.ShowPanel(PanelType.Settings);
    }

    public void ShowListingPlayers()
    {
        this.SetListMode(MainListMode.Players);
        if (this.Config.PlayerListFilter != PlayerListFilter.SelectedPartyFinder)
        {
            this.FilterBeforeListing = this.Config.PlayerListFilter;
        }

        this.ShowPlayerListFilter(PlayerListFilter.SelectedPartyFinder);
    }

    public void RestoreListFilter()
    {
        if (this.Config.PlayerListFilter == PlayerListFilter.SelectedPartyFinder)
        {
            this.ShowPlayerListFilter(this.FilterBeforeListing);
        }
    }

    public void ShowCurrentParty()
    {
        this.SetListMode(MainListMode.Players);
        this.ShowPlayerListFilter(PlayerListFilter.CurrentParty);
    }

    private void ShowPlayerListFilter(PlayerListFilter list_filter) => this.ShowPlayerList(new PlayerListState(list_filter, string.Empty));

    private void RememberPlayerList() => this.ListLeftByPlayer = new PlayerListState(this.Config.PlayerListFilter, this.Config.SearchInput);

    private void SetListMode(MainListMode mode, PlayerListState? player_list = null)
    {
        if (this.Config.MainListMode != mode)
        {
            this.RememberOpenItem();
            this.Config.MainListMode = mode;
            if (mode == MainListMode.Players)
            {
                this.ShowPlayerList(player_list ?? EveryPlayer);
            }
            else
            {
                this.SaveConfigAndClearCache();
            }
        }
    }

    private void ShowPlayerList(PlayerListState player_list)
    {
        this.Config.PlayerListFilter = player_list.Filter;
        this.Config.SearchInput = player_list.SearchInput;
        ServiceContext.PlayerCacheService.InvalidatePlayerGroups();
        ServiceContext.PlayerCacheService.Resort();
        this.SaveConfigAndClearCache();
    }

    private void SaveConfigAndClearCache()
    {
        ServiceContext.ConfigService.SaveConfig(this.Config);
        this.PlayerListLoader.ClearCacheNow();
    }

    private static MainListMode ListModeForEncounter(int encounter_id)
    {
        var openedEncounter = PlayerEncounterService.GetEncounter(encounter_id);
        var isOverworld = openedEncounter != null &&
                          (openedEncounter.IsZoneVisit ||
                           openedEncounter.IsHuntTrain ||
                           openedEncounter.IsFateFarm ||
                           openedEncounter.IsInteraction);
        return isOverworld ? MainListMode.Overworld : MainListMode.Encounters;
    }

    private static MainListMode ListModeFor(bool is_your_character) => is_your_character ? MainListMode.Characters : MainListMode.Players;

    #endregion

    #region Loading

    public void ReloadPlayer()
    {
        this.PlayerListLoader.ClearCache();
        var reloadedPlayer = this.SelectedPlayer == null ? null : ServiceContext.PlayerDataService.GetPlayer(this.SelectedPlayer.Id);
        if (reloadedPlayer != null)
        {
            this.LoadPlayer(reloadedPlayer);
        }
    }

    public void RefreshSelectedPlayer(int player_id)
    {
        var refreshedPlayer = this.SelectedPlayerId == player_id ? ServiceContext.PlayerDataService.GetPlayer(player_id) : null;
        if (refreshedPlayer != null)
        {
            Task.Run(() => this.LoadPlayer(refreshedPlayer));
        }
    }

    private void LoadPlayer(Player player_to_load)
    {
        PlayerView? loadedPlayer = null;
        SafeAction.Run(() => loadedPlayer = PlayerViewMapper.MapPlayer(player_to_load), $"Failed to load the page of player {player_to_load.Id}.");
        if (player_to_load.Id == this.SelectedPlayerId)
        {
            this.SelectedPlayer = loadedPlayer;
            this.IsPlayerLoading = false;
        }
    }

    #endregion

    #region Nested Classes

    private sealed record OpenItem(int PlayerId, int EncounterId, EncounterEvent? Event, long SessionStarted, TabSelector Tabs, int TabIndex, bool IsRunGroup);

    private sealed record PlayerListState(PlayerListFilter Filter, string SearchInput);

    #endregion
}
