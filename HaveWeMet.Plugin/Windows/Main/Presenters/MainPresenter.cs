using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;

namespace HaveWeMet;

public class MainPresenter : IMainPresenter
{
    #region Fields

    private const int CacheChunkSize = 100;
    private const long CacheTtl = 600000;
    private const int OneSecond = 1000;
    private readonly PluginConfig Config;
    private readonly Dictionary<int, List<Player>> PlayerCache = new();
    private readonly Dictionary<string, int> PlayerCountCache = new();
    private PlayerView? SelectedPlayer;
    private int SelectedPlayerId;
    private bool IsPlayerStillLoading;
    private PlayerComponent PlayerComponent = null!;
    private AddPlayerComponent AddPlayerComponent = null!;
    private bool IsPlayerCacheStale;
    private bool IsPlayerCountCacheStale;
    private long PlayerCacheLastUpdated;
    private long PlayerCountCacheLastUpdated;
    private string LastSearchInput = string.Empty;
    private long LastCacheClear = Environment.TickCount64;
    private long LastDelayedCacheClear = Environment.TickCount64;
    private bool PlayerCacheDelayedClear;
    private readonly Dictionary<MainListMode, OpenItem> OpenItems = [];
    private int? ScrollTargetPlayerId;
    private bool IsPlayerFromEncounter;
    private bool IsEncounterFromPlayer;
    private bool IsEncounterFromSession;
    private PlayerListFilter FilterBeforeListing = PlayerListFilter.AllPlayers;
    private static readonly PlayerListState EveryPlayer = new(PlayerListFilter.AllPlayers, string.Empty);
    private PlayerListState ListLeftByPlayer = EveryPlayer;
    private MainListMode LastEncounterMode = MainListMode.Encounters;

    #endregion

    #region Properties

    public SettingsComponent Settings { get; private set; } = null!;

    public Combined Combined { get; set; } = null!;

    public PanelView PanelView { get; set; } = null!;

    public PlayerList PlayerList { get; set; } = null!;

    public bool CanReturnToPlayer => this.IsEncounterFromPlayer &&
                                     this.SelectedPlayer != null;

    public bool CanReturnToEncounter => this.IsPlayerFromEncounter;

    private bool IsPlainList => string.IsNullOrEmpty(this.Config.SearchInput) &&
                                !PlayerListHiding.IsActive;

    public bool IsFarmOpen => this.PlayerComponent.EncounterPage.IsFarmOpen;

    public long SelectedSessionStarted { get; private set; }

    public bool CanReturnToSession => this.IsEncounterFromSession &&
                                      this.SelectedSessionStarted != 0 &&
                                      this.Config.PanelType == PanelType.Encounter;

    public int SelectedEncounterId { get; private set; }

    public int SelectedEventId => this.PlayerComponent.EncounterPage.OpenedEventId;

    #endregion

    #region Constructors

    public MainPresenter()
    {
        this.Config = ServiceContext.ConfigService.GetConfig();
        this.BuildComponents();
        this.BuildViews();
    }

    #endregion

    #region Methods

    public PlayerView? GetSelectedPlayer()
    {
        return this.SelectedPlayer;
    }

    public void ClosePlayer()
    {
        this.SelectedPlayer = null;
        this.SelectedPlayerId = 0;
        this.IsPlayerStillLoading = false;
        this.IsEncounterFromPlayer = false;
        this.IsPlayerFromEncounter = false;
        this.Config.PanelType = PanelType.None;
    }

    public bool IsPlayerLoading()
    {
        return this.IsPlayerStillLoading;
    }

    public int GetPlayersCount()
    {
        this.CheckDelayedCacheClear();
        InvalidateCacheIfStale(this.PlayerCountCache, ref this.PlayerCountCacheLastUpdated, ref this.IsPlayerCountCacheStale);
        this.InvalidateCacheIfSearchChanged();

        var filter = this.Config.PlayerListFilter;
        var cacheKey = this.IsPlainList ?
            filter.ToString() :
            $"{filter}_{this.Config.SearchInput}_{this.Config.SearchType}_{PlayerListHiding.Key}";

        if (this.PlayerCountCache.TryGetValue(cacheKey, out var cachedCount))
        {
            return cachedCount;
        }

        int count;
        if (this.IsPlainList)
        {
            count = this.Config.PlayerListFilter switch
            {
                PlayerListFilter.AllPlayers => ServiceContext.PlayerCacheService.GetAllPlayersCount(),
                PlayerListFilter.CurrentParty => ServiceContext.PlayerCacheService.GetPartyPlayersCount(),
                PlayerListFilter.RecentPlayers => ServiceContext.PlayerCacheService.GetRecentPlayersCount(string.Empty, this.Config.SearchType),
                PlayerListFilter.MostSeenPlayers => ServiceContext.PlayerCacheService.GetRecentPlayersCount(string.Empty, this.Config.SearchType),
                PlayerListFilter.PlayersByCategory => ServiceContext.PlayerCacheService.GetCategoryPlayersCount(this.Config.FilterCategoryId),
                PlayerListFilter.PlayersByTag => ServiceContext.PlayerCacheService.GetTagPlayersCount(this.Config.FilterTagId),
                PlayerListFilter.PlayersByContentType => ServiceContext.PlayerCacheService.GetContentPlayersCount(this.Config.FilterDutyCategory, this.Config.FilterDutyTerritoryId, this.Config.SearchInput, this.Config.SearchType),
                PlayerListFilter.PlayersBySocialList => ServiceContext.PlayerCacheService.GetSocialListPlayersCount(this.Config.FilterSocialListType, this.Config.SearchInput, this.Config.SearchType),
                var list when PlayerMarks.IsMarkList(list) => ServiceContext.PlayerCacheService.GetMarkedPlayersCount(list, this.Config.FilterMarkerId, this.Config.SearchInput, this.Config.SearchType),
                PlayerListFilter.SelectedPartyFinder => ServiceContext.PlayerCacheService.GetViewedListingPlayersCount(),
                _ => 0,
            };
        }
        else
        {
            count = this.Config.PlayerListFilter switch
            {
                PlayerListFilter.AllPlayers => ServiceContext.PlayerCacheService.GetAllPlayersCount(this.Config.SearchInput, this.Config.SearchType),
                PlayerListFilter.CurrentParty => ServiceContext.PlayerCacheService.GetPartyPlayersCount(this.Config.SearchInput, this.Config.SearchType),
                PlayerListFilter.RecentPlayers => ServiceContext.PlayerCacheService.GetRecentPlayersCount(this.Config.SearchInput, this.Config.SearchType),
                PlayerListFilter.MostSeenPlayers => ServiceContext.PlayerCacheService.GetRecentPlayersCount(this.Config.SearchInput, this.Config.SearchType),
                PlayerListFilter.PlayersByCategory => ServiceContext.PlayerCacheService.GetCategoryPlayersCount(this.Config.FilterCategoryId, this.Config.SearchInput, this.Config.SearchType),
                PlayerListFilter.PlayersByTag => ServiceContext.PlayerCacheService.GetTagPlayersCount(this.Config.FilterTagId, this.Config.SearchInput, this.Config.SearchType),
                PlayerListFilter.PlayersByContentType => ServiceContext.PlayerCacheService.GetContentPlayersCount(this.Config.FilterDutyCategory, this.Config.FilterDutyTerritoryId, this.Config.SearchInput, this.Config.SearchType),
                PlayerListFilter.PlayersBySocialList => ServiceContext.PlayerCacheService.GetSocialListPlayersCount(this.Config.FilterSocialListType, this.Config.SearchInput, this.Config.SearchType),
                var list when PlayerMarks.IsMarkList(list) => ServiceContext.PlayerCacheService.GetMarkedPlayersCount(list, this.Config.FilterMarkerId, this.Config.SearchInput, this.Config.SearchType),
                PlayerListFilter.SelectedPartyFinder => ServiceContext.PlayerCacheService.GetViewedListingPlayersCount(this.Config.SearchInput, this.Config.SearchType),
                _ => 0,
            };
        }

        this.PlayerCountCache[cacheKey] = count;
        return count;
    }

    public List<Player> GetPlayersList(int start, int count)
    {
        if (this.IsPlainList)
        {
            return this.Config.PlayerListFilter switch
            {
                PlayerListFilter.AllPlayers => ServiceContext.PlayerCacheService.GetAllPlayers(start, count),
                PlayerListFilter.CurrentParty => ServiceContext.PlayerCacheService.GetPartyPlayers(start, count),
                PlayerListFilter.RecentPlayers => ServiceContext.PlayerCacheService.GetRecentPlayers(start, count, string.Empty, this.Config.SearchType),
                PlayerListFilter.MostSeenPlayers => ServiceContext.PlayerCacheService.GetMostSeenPlayers(start, count, string.Empty, this.Config.SearchType),
                PlayerListFilter.PlayersByCategory => ServiceContext.PlayerCacheService.GetCategoryPlayers(this.Config.FilterCategoryId, start, count),
                PlayerListFilter.PlayersByTag => ServiceContext.PlayerCacheService.GetTagPlayers(this.Config.FilterTagId, start, count),
                PlayerListFilter.PlayersByContentType => ServiceContext.PlayerCacheService.GetContentPlayers(this.Config.FilterDutyCategory, this.Config.FilterDutyTerritoryId, start, count, this.Config.SearchInput, this.Config.SearchType),
                PlayerListFilter.PlayersBySocialList => ServiceContext.PlayerCacheService.GetSocialListPlayers(this.Config.FilterSocialListType, start, count, this.Config.SearchInput, this.Config.SearchType),
                var list when PlayerMarks.IsMarkList(list) => ServiceContext.PlayerCacheService.GetMarkedPlayers(list, this.Config.FilterMarkerId, start, count, this.Config.SearchInput, this.Config.SearchType),
                PlayerListFilter.SelectedPartyFinder => ServiceContext.PlayerCacheService.GetViewedListingPlayers(start, count),
                _ => [],
            };
        }

        return this.Config.PlayerListFilter switch
        {
            PlayerListFilter.AllPlayers => ServiceContext.PlayerCacheService.GetAllPlayers(start, count, this.Config.SearchInput, this.Config.SearchType),
            PlayerListFilter.CurrentParty => ServiceContext.PlayerCacheService.GetPartyPlayers(start, count, this.Config.SearchInput, this.Config.SearchType),
            PlayerListFilter.RecentPlayers => ServiceContext.PlayerCacheService.GetRecentPlayers(start, count, this.Config.SearchInput, this.Config.SearchType),
            PlayerListFilter.MostSeenPlayers => ServiceContext.PlayerCacheService.GetMostSeenPlayers(start, count, this.Config.SearchInput, this.Config.SearchType),
            PlayerListFilter.PlayersByCategory => ServiceContext.PlayerCacheService.GetCategoryPlayers(this.Config.FilterCategoryId, start, count, this.Config.SearchInput, this.Config.SearchType),
            PlayerListFilter.PlayersByTag => ServiceContext.PlayerCacheService.GetTagPlayers(this.Config.FilterTagId, start, count, this.Config.SearchInput, this.Config.SearchType),
            PlayerListFilter.PlayersByContentType => ServiceContext.PlayerCacheService.GetContentPlayers(this.Config.FilterDutyCategory, this.Config.FilterDutyTerritoryId, start, count, this.Config.SearchInput, this.Config.SearchType),
            PlayerListFilter.PlayersBySocialList => ServiceContext.PlayerCacheService.GetSocialListPlayers(this.Config.FilterSocialListType, start, count, this.Config.SearchInput, this.Config.SearchType),
            var list when PlayerMarks.IsMarkList(list) => ServiceContext.PlayerCacheService.GetMarkedPlayers(list, this.Config.FilterMarkerId, start, count, this.Config.SearchInput, this.Config.SearchType),
            PlayerListFilter.SelectedPartyFinder => ServiceContext.PlayerCacheService.GetViewedListingPlayers(start, count, this.Config.SearchInput, this.Config.SearchType),
            _ => [],
        };
    }

    public List<Player> GetPlayers(int display_start, int display_end)
    {
        if (!PlayerSearchService.IsValidSearch(this.Config.SearchInput))
        {
            return []; // Return empty if the search input is invalid
        }

        InvalidateCacheIfStale(this.PlayerCache, ref this.PlayerCacheLastUpdated, ref this.IsPlayerCacheStale);
        this.InvalidateCacheIfSearchChanged();

        var currentTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        if (this.IsPlayerCacheStale &&
            currentTime - this.PlayerCacheLastUpdated > CacheTtl)
        {
            this.PlayerCache.Clear();
            this.IsPlayerCacheStale = false;
            this.PlayerCacheLastUpdated = currentTime;
        }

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

    public void ShowListingPlayers()
    {
        this.SetListMode(MainListMode.Players);
        if (this.Config.PlayerListFilter != PlayerListFilter.SelectedPartyFinder)
        {
            this.FilterBeforeListing = this.Config.PlayerListFilter;
        }

        this.ShowPlayerListFilter(PlayerListFilter.SelectedPartyFinder);
    }

    public void ShowCurrentParty()
    {
        this.SetListMode(MainListMode.Players);
        this.ShowPlayerListFilter(PlayerListFilter.CurrentParty);
    }

    public void RestoreListFilter()
    {
        if (this.Config.PlayerListFilter == PlayerListFilter.SelectedPartyFinder)
        {
            this.ShowPlayerListFilter(this.FilterBeforeListing);
        }
    }

    public void OpenPlayerInList(Player player, PlayerListFilter list_filter)
    {
        this.SelectPlayer(player);
        this.ShowPlayerListFilter(list_filter);
        this.ScrollTargetPlayerId = player.Id;
        this.ShowPanel(PanelType.Player);
    }

    public int? ConsumeScrollTargetIndex()
    {
        if (this.ScrollTargetPlayerId == null)
        {
            return null;
        }

        var targetPlayerId = this.ScrollTargetPlayerId.Value;
        this.ScrollTargetPlayerId = null;
        var index = this.GetPlayersList(0, this.GetPlayersCount()).FindIndex(player => player.Id == targetPlayerId);
        return index >= 0 ? index : null;
    }

    public void OpenPlayer(Player player)
    {
        this.SelectPlayer(player);
        this.ShowPanel(PanelType.Player);
    }

    public void OpenPlayerFromEncounter(Player player)
    {
        this.OpenPlayer(player);
        this.IsPlayerFromEncounter = true;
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

    public void OpenFarm(FarmParty farm)
    {
        this.OpenEncounter(farm.Latest.EncounterId);
        this.PlayerComponent.EncounterPage.OpenFarm(farm);
    }

    public void OpenFarmFromPlayer(FarmParty farm)
    {
        this.OpenEncounterFromPlayer(farm.Latest.EncounterId);
        this.PlayerComponent.EncounterPage.OpenFarm(farm);
    }

    public void ShowFarmInPlace(FarmParty farm)
    {
        this.SelectedEncounterId = farm.Latest.EncounterId;
        this.PlayerComponent.EncounterPage.OpenFarm(farm);
    }

    public void ShowEncounterInPlace(int encounter_id)
    {
        this.SelectedEncounterId = encounter_id;
        this.PlayerComponent.EncounterPage.Open(encounter_id);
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
        this.PlayerComponent.SessionPage.Open(started);
        this.ShowPanel(PanelType.Session);
    }

    public void CloseSession()
    {
        this.SelectedSessionStarted = 0;
        this.PlayerComponent.SessionPage.Close();
        this.HidePanel();
    }

    public void OpenEncounterFromSession(int encounter_id)
    {
        this.ShowEncounter(encounter_id);
        this.IsEncounterFromPlayer = false;
        this.IsPlayerFromEncounter = false;
        this.IsEncounterFromSession = true;
    }

    public void ReturnToSession()
    {
        if (this.CanReturnToSession)
        {
            this.OpenSession(this.SelectedSessionStarted);
        }
    }

    public void OpenEvent(EncounterEvent encounter_event)
    {
        this.OpenEncounter(encounter_event.EncounterId);
        this.PlayerComponent.EncounterPage.OpenEvent(encounter_event);
    }

    public void OpenEventFromPlayer(EncounterEvent encounter_event)
    {
        this.OpenEncounterFromPlayer(encounter_event.EncounterId);
        this.PlayerComponent.EncounterPage.OpenEvent(encounter_event);
    }

    public void CloseEncounter()
    {
        this.SelectedEncounterId = 0;
        this.IsEncounterFromPlayer = false;
        this.IsPlayerFromEncounter = false;
        this.PlayerComponent.EncounterPage.Close();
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
        if (!this.IsPlayerFromEncounter)
        {
            return;
        }

        var hasPlayer = this.SelectedPlayer != null;
        this.RememberPlayerList();
        this.SetListMode(this.LastEncounterMode);
        this.RestoreOpenItem(this.LastEncounterMode);
        this.IsEncounterFromPlayer = hasPlayer;
        this.IsPlayerFromEncounter = hasPlayer;
    }

    private void ShowEncounter(int encounter_id)
    {
        this.LastEncounterMode = ListModeForEncounter(encounter_id);
        this.SetListMode(this.LastEncounterMode);
        this.SelectedEncounterId = encounter_id;
        this.PlayerComponent.EncounterPage.Open(encounter_id);
        this.ShowPanel(PanelType.Encounter);
    }

    public void TogglePanel(PanelType panel_type)
    {
        this.CurrentPanelView().TogglePanel(panel_type);
    }

    public void HidePanel()
    {
        this.CurrentPanelView().HidePanel();
    }

    public void ShowPanel(PanelType panel_type)
    {
        this.CurrentPanelView().ShowPanel(panel_type);
    }

    /// <summary>
    /// Clears the cache and triggers a rebuild.
    /// </summary>
    /// <remarks>
    /// Only allowed once every 1 second.
    /// If the cooldown is active, any new clear request will be
    /// pushed into a delayed pool which gets processed after 1 second
    /// </remarks>
    public void ClearCache()
    {
        if (Environment.TickCount64 < this.LastCacheClear)
        {
            this.PlayerCacheDelayedClear = true;
            return;
        }

        this.LastCacheClear = Environment.TickCount64 + OneSecond;
        this.LastDelayedCacheClear = Environment.TickCount64 + OneSecond;
        this.ClearCacheNow();
    }

    private void ClearCacheNow()
    {
        this.IsPlayerCountCacheStale = true;
        this.IsPlayerCacheStale = true;
        this.PlayerCache.Clear();
        this.PlayerCountCache.Clear();
    }

    public void RememberOpenItem()
    {
        if (this.Config.PanelType == PanelType.Settings)
        {
            return;
        }

        if (this.CurrentOpenItem() is not { } item)
        {
            this.OpenItems.Remove(this.Config.MainListMode);
        }
        else if (BelongsTo(item, this.Config.MainListMode))
        {
            this.OpenItems[this.Config.MainListMode] = item;
        }
    }

    private static bool BelongsTo(OpenItem item, MainListMode mode)
    {
        if (item.SessionStarted != 0)
        {
            return mode == MainListMode.Overworld;
        }

        if (item.EncounterId != 0)
        {
            return ListModeForEncounter(item.EncounterId) == mode;
        }

        return ServiceContext.PlayerCacheService.GetPlayer(item.PlayerId) is { } player &&
               ListModeFor(player.IsYourCharacter) == mode;
    }

    private OpenItem? CurrentOpenItem()
    {
        return this.Config.PanelType switch
        {
            PanelType.Player when this.SelectedPlayerId != 0 => ItemOn(this.PlayerComponent.PlayerTabs, player_id: this.SelectedPlayerId),
            PanelType.Encounter when this.SelectedEncounterId != 0 => ItemOn(this.PlayerComponent.EncounterPage.Tabs, encounter_id: this.SelectedEncounterId, open_event: this.PlayerComponent.EncounterPage.CurrentEvent, is_farm: this.IsFarmOpen),
            PanelType.Session when this.SelectedSessionStarted != 0 => ItemOn(this.PlayerComponent.SessionPage.Tabs, session_started: this.SelectedSessionStarted),
            _ => null,
        };
    }

    private static OpenItem ItemOn(PillTabs tabs, int player_id = 0, int encounter_id = 0, EncounterEvent? open_event = null, long session_started = 0, bool is_farm = false)
    {
        return new(player_id, encounter_id, open_event, session_started, tabs, tabs.CurrentIndex, is_farm);
    }

    public void RestoreOpenItem(MainListMode mode)
    {
        if (!this.OpenItems.TryGetValue(mode, out var item) ||
            !BelongsTo(item, mode))
        {
            this.HidePanel();
            return;
        }

        if (item.SessionStarted != 0)
        {
            this.OpenSession(item.SessionStarted);
        }
        else if (item.Event is { } encounterEvent &&
                 PlayerEncounterService.GetEncounter(encounterEvent.EncounterId) != null)
        {
            this.OpenEvent(encounterEvent);
        }
        else if (item.IsFarm &&
                 FarmParties.Find(item.EncounterId) is { } farm)
        {
            this.OpenFarm(farm);
        }
        else if (item.EncounterId != 0 &&
                 PlayerEncounterService.GetEncounter(item.EncounterId) != null)
        {
            this.OpenEncounter(item.EncounterId);
        }
        else if (item.PlayerId != 0 &&
                 ServiceContext.PlayerCacheService.GetPlayer(item.PlayerId) is { } player)
        {
            this.OpenPlayer(player);
        }
        else
        {
            this.HidePanel();
            return;
        }

        item.Tabs.Select(item.TabIndex);
    }

    private void RememberPlayerList()
    {
        this.ListLeftByPlayer = new PlayerListState(this.Config.PlayerListFilter, this.Config.SearchInput);
    }

    public void SelectPlayer(Player player)
    {
        this.IsPlayerStillLoading = true;

        this.SetListMode(ListModeFor(player.IsYourCharacter));
        this.IsPlayerFromEncounter = false;
        this.SelectedPlayerId = player.Id;
        this.SelectedEncounterId = 0;
        this.PlayerComponent.ShowFirstTab();

        Task.Run(() => this.LoadPlayer(player));
    }

    private static MainListMode ListModeForEncounter(int encounter_id)
    {
        return PlayerEncounterService.GetEncounter(encounter_id) is { } encounter &&
               (encounter.IsZoneVisit ||
                encounter.IsHuntTrain ||
                encounter.IsFateFarm ||
                encounter.IsInteraction)
            ? MainListMode.Overworld
            : MainListMode.Encounters;
    }

    private static MainListMode ListModeFor(bool is_your_character)
    {
        return is_your_character ? MainListMode.Characters : MainListMode.Players;
    }

    private bool SetListMode(MainListMode mode, PlayerListState? player_list = null)
    {
        if (this.Config.MainListMode == mode)
        {
            return false;
        }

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

        return true;
    }

    private void ShowPlayerListFilter(PlayerListFilter list_filter)
    {
        this.ShowPlayerList(new PlayerListState(list_filter, string.Empty));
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

    public void OpenConfig(ConfigMenuOption config_menu_option)
    {
        this.Settings.Select(config_menu_option);
        this.ShowPanel(PanelType.Settings);
    }

    public void OpenBatchDelete(DataActionType action)
    {
        this.Settings.ShowBatchDelete(action);
        this.ShowPanel(PanelType.Settings);
    }

    public void ReloadPlayer()
    {
        Plugin.PluginLog.Verbose("Entering MainPresenter.ReloadPlayer()");
        this.ClearCache();
        if (this.SelectedPlayer == null)
        {
            return;
        }

        var player = ServiceContext.PlayerDataService.GetPlayer(this.SelectedPlayer.Id);
        if (player == null)
        {
            return;
        }

        this.LoadPlayer(player);
    }

    public void RefreshSelectedPlayer(int player_id)
    {
        if (this.SelectedPlayerId == player_id &&
            ServiceContext.PlayerDataService.GetPlayer(player_id) is { } player)
        {
            Task.Run(() => this.LoadPlayer(player));
        }
    }

    private static void InvalidateCacheIfStale(IDictionary cache, ref long last_updated, ref bool is_stale)
    {
        var currentTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        if (is_stale &&
            currentTime - last_updated > CacheTtl)
        {
            cache.Clear();
            last_updated = currentTime;
            is_stale = false;
        }
    }

    private void InvalidateCacheIfSearchChanged()
    {
        if (this.LastSearchInput != this.Config.SearchInput)
        {
            this.ClearCacheNow();
            this.LastSearchInput = this.Config.SearchInput;
        }
    }

    private IViewWithPanel CurrentPanelView()
    {
        return this.Config.IsWindowCombined ? this.Combined : this.PlayerList;
    }

    private void LoadPlayer(Player player)
    {
        var loadedPlayer = PlayerViewMapper.MapPlayer(player);
        if (player.Id != this.SelectedPlayerId)
        {
            return;
        }

        this.SelectedPlayer = loadedPlayer;
        this.IsPlayerStillLoading = false;
    }

    private void BuildComponents()
    {
        this.PlayerComponent = new PlayerComponent(this);
        this.AddPlayerComponent = new AddPlayerComponent();
        this.Settings = new SettingsComponent();
    }

    private void BuildViews()
    {
        this.Combined = new Combined("Have We Met##Combined", this.Config, this.PlayerComponent, this.AddPlayerComponent, this)
        {
            IsOpen = this.Config is { IsWindowCombined: true, PreserveMainWindowState: true },
        };
        this.PanelView = new PanelView("Have We Met##PanelView", this.Config, this.PlayerComponent, this.AddPlayerComponent, this)
        {
            IsOpen = this.Config is { IsWindowCombined: false, PreserveMainWindowState: true },
        };
        this.PlayerList = new PlayerList("Have We Met##PlayerList", this.Config, this)
        {
            IsOpen = this.Config is { IsWindowCombined: false, PreserveMainWindowState: true },
        };

        this.PlayerList.OnOpenPanelView += () => this.PanelView.IsOpen = true;
    }

    /// <summary>
    /// Clears the cache after 1 second of delay if there was multiple clear requests before
    /// </summary>
    private void CheckDelayedCacheClear()
    {
        if (!this.PlayerCacheDelayedClear)
        {
            return;
        }

        if (Environment.TickCount64 < this.LastDelayedCacheClear)
        {
            return;
        }

        this.PlayerCacheDelayedClear = false;

        this.IsPlayerCountCacheStale = true;
        this.IsPlayerCacheStale = true;
        this.PlayerCache.Clear();
        this.PlayerCountCache.Clear();
    }

    #endregion

    #region Nested Classes

    private sealed record OpenItem(int PlayerId, int EncounterId, EncounterEvent? Event, long SessionStarted, PillTabs Tabs, int TabIndex, bool IsFarm);

    private sealed record PlayerListState(PlayerListFilter Filter, string SearchInput);

    #endregion
}
