using System;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HaveWeMet;

public class MainPresenter : IMainPresenter
{
    #region Fields

    private const int CacheChunkSize = 100;
    private const int OneSecond = 1000;

    #endregion

    #region Properties

    private PluginConfig Config { get; }
    private Dictionary<int, List<Player>> PlayerCache { get; } = new();
    private Dictionary<string, int> PlayerCountCache { get; } = new();
    private int SelectedPlayerId { get; set; }
    private PlayerComponent PlayerPage { get; }
    private EncounterPageComponent EncounterPage { get; }
    private SessionPageComponent SessionPage { get; }
    private string LastSearchInput { get; set; } = string.Empty;
    private long NextCacheClear { get; set; } = Environment.TickCount64;
    private bool IsCacheClearWaiting { get; set; }
    private Dictionary<MainListMode, OpenItem> OpenItems { get; } = [];
    private int? ScrollTargetPlayerId { get; set; }
    private bool IsPlayerFromEncounter { get; set; }
    private bool IsEncounterFromPlayer { get; set; }
    private bool IsEncounterFromSession { get; set; }
    private PlayerListFilter FilterBeforeListing { get; set; } = PlayerListFilter.AllPlayers;
    private static PlayerListState EveryPlayer { get; } = new(PlayerListFilter.AllPlayers, string.Empty);
    private PlayerListState ListLeftByPlayer { get; set; } = EveryPlayer;
    private MainListMode LastEncounterMode { get; set; } = MainListMode.Encounters;

    public PlayerView? SelectedPlayer { get; private set; }

    public bool IsPlayerLoading { get; private set; }

    public SettingsComponent Settings { get; }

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

        this.PlayerPage = new PlayerComponent(this);
        this.EncounterPage = new EncounterPageComponent(this);
        this.SessionPage = new SessionPageComponent(this);
        this.Settings = new SettingsComponent();
        var rightPanel = new PanelComponent(this.PlayerPage, this.EncounterPage, this.SessionPage, new AddPlayerComponent(), this.Settings);

        this.MainWindow = new CombinedWindow("Have We Met##Combined", this.Config, rightPanel, this)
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
        this.ScrollTargetPlayerId = player_to_open.Id;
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

    private static OpenItem ItemOn(PillTabs tabs, int player_id = 0, int encounter_id = 0, EncounterEvent? open_event = null, long session_started = 0, bool is_run_group = false)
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

    public void TogglePanel(PanelType panel_type) => this.MainWindow.TogglePanel(panel_type);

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
        this.ClearCache();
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

    public int GetPlayersCount()
    {
        if (this.IsCacheClearWaiting && Environment.TickCount64 >= this.NextCacheClear)
        {
            this.IsCacheClearWaiting = false;
            this.ClearCacheNow();
        }

        this.ClearCacheIfSearchChanged();

        var cacheKey = $"{this.Config.PlayerListFilter}_{this.Config.SearchInput}_{this.Config.SearchType}_{SeenMinimum.Key}";

        if (this.PlayerCountCache.TryGetValue(cacheKey, out var cachedCount))
        {
            return cachedCount;
        }

        var count = this.Config.PlayerListFilter switch
        {
            PlayerListFilter.AllPlayers => ServiceContext.PlayerCacheService.GetAllPlayersCount(this.Config.SearchInput, this.Config.SearchType),
            PlayerListFilter.CurrentParty => ServiceContext.PlayerCacheService.GetPartyPlayersCount(this.Config.SearchInput, this.Config.SearchType),
            PlayerListFilter.RecentPlayers => ServiceContext.PlayerCacheService.GetRecentPlayersCount(this.Config.SearchInput, this.Config.SearchType),
            PlayerListFilter.MostSeenPlayers => ServiceContext.PlayerCacheService.GetRecentPlayersCount(this.Config.SearchInput, this.Config.SearchType),
            PlayerListFilter.PlayersByGroup => ServiceContext.PlayerCacheService.GetGroupPlayersCount(this.Config.FilterCategoryId, this.Config.SearchInput, this.Config.SearchType),
            PlayerListFilter.PlayersByTag => ServiceContext.PlayerCacheService.GetTagPlayersCount(this.Config.FilterTagId, this.Config.SearchInput, this.Config.SearchType),
            PlayerListFilter.PlayersByContentType => ServiceContext.PlayerCacheService.GetContentPlayersCount(this.Config.FilterDutyCategory, this.Config.FilterDutyTerritoryId, this.Config.SearchInput, this.Config.SearchType),
            PlayerListFilter.PlayersBySocialList => ServiceContext.PlayerCacheService.GetSocialListPlayersCount(this.Config.FilterSocialListType, this.Config.SearchInput, this.Config.SearchType),
            var list when MarkedPlayerLists.IsMarkList(list) => ServiceContext.PlayerCacheService.GetMarkedPlayersCount(list, this.Config.FilterMarkerId, this.Config.SearchInput, this.Config.SearchType),
            PlayerListFilter.SelectedPartyFinder => ServiceContext.PlayerCacheService.GetViewedListingPlayersCount(this.Config.SearchInput, this.Config.SearchType),
            _ => 0,
        };

        this.PlayerCountCache[cacheKey] = count;
        return count;
    }

    public List<Player> GetPlayers(int display_start, int display_end)
    {
        if (!PlayerSearchService.IsValidSearch(this.Config.SearchInput))
        {
            return [];
        }

        this.ClearCacheIfSearchChanged();

        var playersCount = display_end - display_start;
        var players = new List<Player>(playersCount);

        var startChunkIndex = display_start / CacheChunkSize;
        var endChunkIndex = (display_end - 1) / CacheChunkSize;

        for (var chunkIndex = startChunkIndex; chunkIndex <= endChunkIndex; chunkIndex++)
        {
            if (!this.PlayerCache.TryGetValue(chunkIndex, out var cachedChunk))
            {
                var chunkStart = chunkIndex * CacheChunkSize;
                var chunkEnd = Math.Min(chunkStart + CacheChunkSize, this.GetPlayersCount());
                cachedChunk = this.GetPlayersList(chunkStart, chunkEnd - chunkStart);
                this.PlayerCache[chunkIndex] = cachedChunk;
            }

            var relativeStart = Math.Max(display_start - chunkIndex * CacheChunkSize, 0);
            var relativeEnd = Math.Min(display_end - chunkIndex * CacheChunkSize, cachedChunk.Count);

            for (var i = relativeStart; i < relativeEnd; i++)
            {
                players.Add(cachedChunk[i]);
            }
        }

        return players;
    }

    public List<Player> GetPlayersList(int start, int count)
    {
        return this.Config.PlayerListFilter switch
        {
            PlayerListFilter.AllPlayers => ServiceContext.PlayerCacheService.GetAllPlayers(start, count, this.Config.SearchInput, this.Config.SearchType),
            PlayerListFilter.CurrentParty => ServiceContext.PlayerCacheService.GetPartyPlayers(start, count, this.Config.SearchInput, this.Config.SearchType),
            PlayerListFilter.RecentPlayers => ServiceContext.PlayerCacheService.GetRecentPlayers(start, count, this.Config.SearchInput, this.Config.SearchType),
            PlayerListFilter.MostSeenPlayers => ServiceContext.PlayerCacheService.GetMostSeenPlayers(start, count, this.Config.SearchInput, this.Config.SearchType),
            PlayerListFilter.PlayersByGroup => ServiceContext.PlayerCacheService.GetGroupPlayers(this.Config.FilterCategoryId, start, count, this.Config.SearchInput, this.Config.SearchType),
            PlayerListFilter.PlayersByTag => ServiceContext.PlayerCacheService.GetTagPlayers(this.Config.FilterTagId, start, count, this.Config.SearchInput, this.Config.SearchType),
            PlayerListFilter.PlayersByContentType => ServiceContext.PlayerCacheService.GetContentPlayers(this.Config.FilterDutyCategory, this.Config.FilterDutyTerritoryId, start, count, this.Config.SearchInput, this.Config.SearchType),
            PlayerListFilter.PlayersBySocialList => ServiceContext.PlayerCacheService.GetSocialListPlayers(this.Config.FilterSocialListType, start, count, this.Config.SearchInput, this.Config.SearchType),
            var list when MarkedPlayerLists.IsMarkList(list) => ServiceContext.PlayerCacheService.GetMarkedPlayers(list, this.Config.FilterMarkerId, start, count, this.Config.SearchInput, this.Config.SearchType),
            PlayerListFilter.SelectedPartyFinder => ServiceContext.PlayerCacheService.GetViewedListingPlayers(start, count, this.Config.SearchInput, this.Config.SearchType),
            _ => [],
        };
    }

    public int? ConsumeScrollTargetIndex()
    {
        if (this.ScrollTargetPlayerId == null)
        {
            return null;
        }

        var targetPlayerId = this.ScrollTargetPlayerId.Value;
        this.ScrollTargetPlayerId = null;
        var index = this.GetPlayersList(0, this.GetPlayersCount()).FindIndex(p => p.Id == targetPlayerId);
        return index >= 0 ? index : null;
    }

    public void ReloadPlayer()
    {
        this.ClearCache();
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
        var loadedPlayer = PlayerViewMapper.MapPlayer(player_to_load);
        if (player_to_load.Id == this.SelectedPlayerId)
        {
            this.SelectedPlayer = loadedPlayer;
            this.IsPlayerLoading = false;
        }
    }

    // Runs at most once a second: a call before then waits its turn.
    public void ClearCache()
    {
        if (Environment.TickCount64 < this.NextCacheClear)
        {
            this.IsCacheClearWaiting = true;
        }
        else
        {
            this.NextCacheClear = Environment.TickCount64 + OneSecond;
            this.ClearCacheNow();
        }
    }

    private void ClearCacheNow()
    {
        this.PlayerCache.Clear();
        this.PlayerCountCache.Clear();
    }

    private void ClearCacheIfSearchChanged()
    {
        if (this.LastSearchInput != this.Config.SearchInput)
        {
            this.ClearCacheNow();
            this.LastSearchInput = this.Config.SearchInput;
        }
    }

    #endregion

    #region Nested Classes

    private sealed record OpenItem(int PlayerId, int EncounterId, EncounterEvent? Event, long SessionStarted, PillTabs Tabs, int TabIndex, bool IsRunGroup);

    private sealed record PlayerListState(PlayerListFilter Filter, string SearchInput);

    #endregion
}
