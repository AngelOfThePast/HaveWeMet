using System;
using System.Collections;
using System.Collections.Generic;
using System.Threading.Tasks;
using HaveWeMet.Data;
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Windows.Components;
using HaveWeMet.Windows.Config.Components;
using HaveWeMet.Windows.Main.Components;
using HaveWeMet.Windows.Main.Views;
using HaveWeMet.Windows.ViewModels;
using HaveWeMet.Windows.ViewModels.Mappers;

namespace HaveWeMet.Windows.Main.Presenters;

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

    public bool CanReturnToPlayer => IsEncounterFromPlayer && SelectedPlayer != null;

    public bool CanReturnToEncounter => IsPlayerFromEncounter;

    private bool IsPlainList => string.IsNullOrEmpty(Config.SearchInput) && !PlayerListHiding.IsActive;

    public bool IsFarmOpen => PlayerComponent.EncounterPage.IsFarmOpen;

    public long SelectedSessionStarted { get; private set; }

    public bool CanReturnToSession => IsEncounterFromSession && SelectedSessionStarted != 0 && Config.PanelType == PanelType.Encounter;

    public int SelectedEncounterId { get; private set; }

    public int SelectedEventId => PlayerComponent.EncounterPage.OpenedEventId;

    #endregion

    #region Constructors

    public MainPresenter()
    {
        Config = ServiceContext.ConfigService.GetConfig();
        BuildComponents();
        BuildViews();
    }

    #endregion

    #region Methods

    public PlayerView? GetSelectedPlayer() => SelectedPlayer;

    public void ClosePlayer()
    {
        SelectedPlayer = null;
        SelectedPlayerId = 0;
        IsPlayerStillLoading = false;
        IsEncounterFromPlayer = false;
        IsPlayerFromEncounter = false;
        Config.PanelType = PanelType.None;
    }

    public bool IsPlayerLoading() => IsPlayerStillLoading;

    public int GetPlayersCount()
    {
        CheckDelayedCacheClear();
        InvalidateCacheIfStale(PlayerCountCache, ref PlayerCountCacheLastUpdated, ref IsPlayerCountCacheStale);
        InvalidateCacheIfSearchChanged();

        var filter = Config.PlayerListFilter;
        var cacheKey = IsPlainList ?
            filter.ToString() :
            $"{filter}_{Config.SearchInput}_{Config.SearchType}_{PlayerListHiding.Key}";

        if (PlayerCountCache.TryGetValue(cacheKey, out var cachedCount))
        {
            return cachedCount;
        }

        int count;
        if (IsPlainList)
        {
            count = Config.PlayerListFilter switch
            {
                PlayerListFilter.AllPlayers => ServiceContext.PlayerCacheService.GetAllPlayersCount(),
                PlayerListFilter.CurrentParty => ServiceContext.PlayerCacheService.GetPartyPlayersCount(),
                PlayerListFilter.RecentPlayers => ServiceContext.PlayerCacheService.GetRecentPlayersCount(string.Empty, Config.SearchType),
                PlayerListFilter.MostSeenPlayers => ServiceContext.PlayerCacheService.GetRecentPlayersCount(string.Empty, Config.SearchType),
                PlayerListFilter.PlayersByCategory => ServiceContext.PlayerCacheService.GetCategoryPlayersCount(Config.FilterCategoryId),
                PlayerListFilter.PlayersByTag => ServiceContext.PlayerCacheService.GetTagPlayersCount(Config.FilterTagId),
                PlayerListFilter.PlayersByContentType => ServiceContext.PlayerCacheService.GetContentPlayersCount(Config.FilterDutyCategory, Config.FilterDutyTerritoryId, Config.SearchInput, Config.SearchType),
                PlayerListFilter.PlayersBySocialList => ServiceContext.PlayerCacheService.GetSocialListPlayersCount(Config.FilterSocialListType, Config.SearchInput, Config.SearchType),
                var list when PlayerMarks.IsMarkList(list) => ServiceContext.PlayerCacheService.GetMarkedPlayersCount(list, Config.FilterMarkerId, Config.SearchInput, Config.SearchType),
                PlayerListFilter.SelectedPartyFinder => ServiceContext.PlayerCacheService.GetViewedListingPlayersCount(),
                _ => 0,
            };
        }
        else
        {
            count = Config.PlayerListFilter switch
            {
                PlayerListFilter.AllPlayers => ServiceContext.PlayerCacheService.GetAllPlayersCount(Config.SearchInput, Config.SearchType),
                PlayerListFilter.CurrentParty => ServiceContext.PlayerCacheService.GetPartyPlayersCount(Config.SearchInput, Config.SearchType),
                PlayerListFilter.RecentPlayers => ServiceContext.PlayerCacheService.GetRecentPlayersCount(Config.SearchInput, Config.SearchType),
                PlayerListFilter.MostSeenPlayers => ServiceContext.PlayerCacheService.GetRecentPlayersCount(Config.SearchInput, Config.SearchType),
                PlayerListFilter.PlayersByCategory => ServiceContext.PlayerCacheService.GetCategoryPlayersCount(Config.FilterCategoryId, Config.SearchInput, Config.SearchType),
                PlayerListFilter.PlayersByTag => ServiceContext.PlayerCacheService.GetTagPlayersCount(Config.FilterTagId, Config.SearchInput, Config.SearchType),
                PlayerListFilter.PlayersByContentType => ServiceContext.PlayerCacheService.GetContentPlayersCount(Config.FilterDutyCategory, Config.FilterDutyTerritoryId, Config.SearchInput, Config.SearchType),
                PlayerListFilter.PlayersBySocialList => ServiceContext.PlayerCacheService.GetSocialListPlayersCount(Config.FilterSocialListType, Config.SearchInput, Config.SearchType),
                var list when PlayerMarks.IsMarkList(list) => ServiceContext.PlayerCacheService.GetMarkedPlayersCount(list, Config.FilterMarkerId, Config.SearchInput, Config.SearchType),
                PlayerListFilter.SelectedPartyFinder => ServiceContext.PlayerCacheService.GetViewedListingPlayersCount(Config.SearchInput, Config.SearchType),
                _ => 0,
            };
        }

        PlayerCountCache[cacheKey] = count;
        return count;
    }

    public List<Player> GetPlayersList(int start, int count)
    {
        if (IsPlainList)
        {
            return Config.PlayerListFilter switch
            {
                PlayerListFilter.AllPlayers => ServiceContext.PlayerCacheService.GetAllPlayers(start, count),
                PlayerListFilter.CurrentParty => ServiceContext.PlayerCacheService.GetPartyPlayers(start, count),
                PlayerListFilter.RecentPlayers => ServiceContext.PlayerCacheService.GetRecentPlayers(start, count, string.Empty, Config.SearchType),
                PlayerListFilter.MostSeenPlayers => ServiceContext.PlayerCacheService.GetMostSeenPlayers(start, count, string.Empty, Config.SearchType),
                PlayerListFilter.PlayersByCategory => ServiceContext.PlayerCacheService.GetCategoryPlayers(Config.FilterCategoryId, start, count),
                PlayerListFilter.PlayersByTag => ServiceContext.PlayerCacheService.GetTagPlayers(Config.FilterTagId, start, count),
                PlayerListFilter.PlayersByContentType => ServiceContext.PlayerCacheService.GetContentPlayers(Config.FilterDutyCategory, Config.FilterDutyTerritoryId, start, count, Config.SearchInput, Config.SearchType),
                PlayerListFilter.PlayersBySocialList => ServiceContext.PlayerCacheService.GetSocialListPlayers(Config.FilterSocialListType, start, count, Config.SearchInput, Config.SearchType),
                var list when PlayerMarks.IsMarkList(list) => ServiceContext.PlayerCacheService.GetMarkedPlayers(list, Config.FilterMarkerId, start, count, Config.SearchInput, Config.SearchType),
                PlayerListFilter.SelectedPartyFinder => ServiceContext.PlayerCacheService.GetViewedListingPlayers(start, count),
                _ => [],
            };
        }

        return Config.PlayerListFilter switch
        {
            PlayerListFilter.AllPlayers => ServiceContext.PlayerCacheService.GetAllPlayers(start, count, Config.SearchInput, Config.SearchType),
            PlayerListFilter.CurrentParty => ServiceContext.PlayerCacheService.GetPartyPlayers(start, count, Config.SearchInput, Config.SearchType),
            PlayerListFilter.RecentPlayers => ServiceContext.PlayerCacheService.GetRecentPlayers(start, count, Config.SearchInput, Config.SearchType),
            PlayerListFilter.MostSeenPlayers => ServiceContext.PlayerCacheService.GetMostSeenPlayers(start, count, Config.SearchInput, Config.SearchType),
            PlayerListFilter.PlayersByCategory => ServiceContext.PlayerCacheService.GetCategoryPlayers(Config.FilterCategoryId, start, count, Config.SearchInput, Config.SearchType),
            PlayerListFilter.PlayersByTag => ServiceContext.PlayerCacheService.GetTagPlayers(Config.FilterTagId, start, count, Config.SearchInput, Config.SearchType),
            PlayerListFilter.PlayersByContentType => ServiceContext.PlayerCacheService.GetContentPlayers(Config.FilterDutyCategory, Config.FilterDutyTerritoryId, start, count, Config.SearchInput, Config.SearchType),
            PlayerListFilter.PlayersBySocialList => ServiceContext.PlayerCacheService.GetSocialListPlayers(Config.FilterSocialListType, start, count, Config.SearchInput, Config.SearchType),
            var list when PlayerMarks.IsMarkList(list) => ServiceContext.PlayerCacheService.GetMarkedPlayers(list, Config.FilterMarkerId, start, count, Config.SearchInput, Config.SearchType),
            PlayerListFilter.SelectedPartyFinder => ServiceContext.PlayerCacheService.GetViewedListingPlayers(start, count, Config.SearchInput, Config.SearchType),
            _ => [],
        };
    }

    public List<Player> GetPlayers(int displayStart, int displayEnd)
    {
        if (!PlayerSearchService.IsValidSearch(Config.SearchInput))
        {
            return []; // Return empty if the search input is invalid
        }

        InvalidateCacheIfStale(PlayerCache, ref PlayerCacheLastUpdated, ref IsPlayerCacheStale);
        InvalidateCacheIfSearchChanged();

        var currentTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        if (IsPlayerCacheStale && currentTime - PlayerCacheLastUpdated > CacheTtl)
        {
            PlayerCache.Clear();
            IsPlayerCacheStale = false;
            PlayerCacheLastUpdated = currentTime;
        }

        var playersCount = displayEnd - displayStart;
        var players = new List<Player>(playersCount);

        var startChunkIndex = displayStart / CacheChunkSize;
        var endChunkIndex = (displayEnd - 1) / CacheChunkSize;

        for (var chunkIndex = startChunkIndex; chunkIndex <= endChunkIndex; chunkIndex++)
        {
            if (!PlayerCache.TryGetValue(chunkIndex, out var cachedChunk))
            {
                var chunkStart = chunkIndex * CacheChunkSize;
                var chunkEnd = Math.Min(chunkStart + CacheChunkSize, GetPlayersCount());
                cachedChunk = GetPlayersList(chunkStart, chunkEnd - chunkStart);
                PlayerCache[chunkIndex] = cachedChunk;
            }

            var relativeStart = Math.Max(displayStart - chunkIndex * CacheChunkSize, 0);
            var relativeEnd = Math.Min(displayEnd - chunkIndex * CacheChunkSize, cachedChunk.Count);

            for (var i = relativeStart; i < relativeEnd; i++)
            {
                players.Add(cachedChunk[i]);
            }
        }

        return players;
    }

    public void ShowListingPlayers()
    {
        SetListMode(MainListMode.Players);
        if (Config.PlayerListFilter != PlayerListFilter.SelectedPartyFinder)
        {
            FilterBeforeListing = Config.PlayerListFilter;
        }

        ShowPlayerListFilter(PlayerListFilter.SelectedPartyFinder);
    }

    public void ShowCurrentParty()
    {
        SetListMode(MainListMode.Players);
        ShowPlayerListFilter(PlayerListFilter.CurrentParty);
    }

    public void RestoreListFilter()
    {
        if (Config.PlayerListFilter == PlayerListFilter.SelectedPartyFinder)
        {
            ShowPlayerListFilter(FilterBeforeListing);
        }
    }

    public void OpenPlayerInList(Player player, PlayerListFilter listFilter)
    {
        SelectPlayer(player);
        ShowPlayerListFilter(listFilter);
        ScrollTargetPlayerId = player.Id;
        ShowPanel(PanelType.Player);
    }

    public int? ConsumeScrollTargetIndex()
    {
        if (ScrollTargetPlayerId == null)
        {
            return null;
        }

        var targetPlayerId = ScrollTargetPlayerId.Value;
        ScrollTargetPlayerId = null;
        var index = GetPlayersList(0, GetPlayersCount()).FindIndex(player => player.Id == targetPlayerId);
        return index >= 0 ? index : null;
    }

    public void OpenPlayer(Player player)
    {
        SelectPlayer(player);
        ShowPanel(PanelType.Player);
    }

    public void OpenPlayerFromEncounter(Player player)
    {
        OpenPlayer(player);
        IsPlayerFromEncounter = true;
    }

    public void OpenEncounter(int encounterId)
    {
        IsEncounterFromPlayer = false;
        IsEncounterFromSession = false;
        IsPlayerFromEncounter = false;
        ShowEncounter(encounterId);
    }

    public void OpenEncounterFromPlayer(int encounterId)
    {
        var hasPlayer = SelectedPlayer != null;
        RememberPlayerList();
        ShowEncounter(encounterId);
        IsEncounterFromPlayer = hasPlayer;
        IsEncounterFromSession = false;
    }

    public void OpenFarm(FarmParty farm)
    {
        OpenEncounter(farm.Latest.EncounterId);
        PlayerComponent.EncounterPage.OpenFarm(farm);
    }

    public void OpenFarmFromPlayer(FarmParty farm)
    {
        OpenEncounterFromPlayer(farm.Latest.EncounterId);
        PlayerComponent.EncounterPage.OpenFarm(farm);
    }

    public void ShowFarmInPlace(FarmParty farm)
    {
        SelectedEncounterId = farm.Latest.EncounterId;
        PlayerComponent.EncounterPage.OpenFarm(farm);
    }

    public void ShowEncounterInPlace(int encounterId)
    {
        SelectedEncounterId = encounterId;
        PlayerComponent.EncounterPage.Open(encounterId);
    }

    public void OpenSession(long started)
    {
        SelectedSessionStarted = started;
        SelectedEncounterId = 0;
        IsEncounterFromSession = false;
        IsEncounterFromPlayer = false;
        IsPlayerFromEncounter = false;
        LastEncounterMode = MainListMode.Overworld;
        SetListMode(MainListMode.Overworld);
        PlayerComponent.SessionPage.Open(started);
        ShowPanel(PanelType.Session);
    }

    public void CloseSession()
    {
        SelectedSessionStarted = 0;
        PlayerComponent.SessionPage.Close();
        HidePanel();
    }

    public void OpenEncounterFromSession(int encounterId)
    {
        ShowEncounter(encounterId);
        IsEncounterFromPlayer = false;
        IsPlayerFromEncounter = false;
        IsEncounterFromSession = true;
    }

    public void ReturnToSession()
    {
        if (CanReturnToSession)
        {
            OpenSession(SelectedSessionStarted);
        }
    }

    public void OpenEvent(EncounterEvent encounterEvent)
    {
        OpenEncounter(encounterEvent.EncounterId);
        PlayerComponent.EncounterPage.OpenEvent(encounterEvent);
    }

    public void OpenEventFromPlayer(EncounterEvent encounterEvent)
    {
        OpenEncounterFromPlayer(encounterEvent.EncounterId);
        PlayerComponent.EncounterPage.OpenEvent(encounterEvent);
    }

    public void CloseEncounter()
    {
        SelectedEncounterId = 0;
        IsEncounterFromPlayer = false;
        IsPlayerFromEncounter = false;
        PlayerComponent.EncounterPage.Close();
        HidePanel();
    }

    public void ReturnToPlayer()
    {
        SetListMode(ListModeFor(SelectedPlayer?.IsYourCharacter == true), ListLeftByPlayer);
        SelectedEncounterId = 0;
        IsPlayerFromEncounter = true;
        ShowPanel(PanelType.Player);
    }

    public void ReturnToEncounter()
    {
        if (!IsPlayerFromEncounter)
        {
            return;
        }

        var hasPlayer = SelectedPlayer != null;
        RememberPlayerList();
        SetListMode(LastEncounterMode);
        RestoreOpenItem(LastEncounterMode);
        IsEncounterFromPlayer = hasPlayer;
        IsPlayerFromEncounter = hasPlayer;
    }

    private void ShowEncounter(int encounterId)
    {
        LastEncounterMode = ListModeForEncounter(encounterId);
        SetListMode(LastEncounterMode);
        SelectedEncounterId = encounterId;
        PlayerComponent.EncounterPage.Open(encounterId);
        ShowPanel(PanelType.Encounter);
    }

    public void TogglePanel(PanelType panelType) => CurrentPanelView().TogglePanel(panelType);

    public void HidePanel() => CurrentPanelView().HidePanel();

    public void ShowPanel(PanelType panelType) => CurrentPanelView().ShowPanel(panelType);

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
        if (Environment.TickCount64 < LastCacheClear)
        {
            PlayerCacheDelayedClear = true;
            return;
        }

        LastCacheClear = Environment.TickCount64 + OneSecond;
        LastDelayedCacheClear = Environment.TickCount64 + OneSecond;
        ClearCacheNow();
    }

    private void ClearCacheNow()
    {
        IsPlayerCountCacheStale = true;
        IsPlayerCacheStale = true;
        PlayerCache.Clear();
        PlayerCountCache.Clear();
    }

    public void RememberOpenItem()
    {
        if (Config.PanelType == PanelType.Settings)
        {
            return;
        }

        if (CurrentOpenItem() is not { } item)
        {
            OpenItems.Remove(Config.MainListMode);
        }
        else if (BelongsTo(item, Config.MainListMode))
        {
            OpenItems[Config.MainListMode] = item;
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

        return ServiceContext.PlayerCacheService.GetPlayer(item.PlayerId) is { } player && ListModeFor(player.IsYourCharacter) == mode;
    }

    private OpenItem? CurrentOpenItem() => Config.PanelType switch
    {
        PanelType.Player when SelectedPlayerId != 0 => ItemOn(PlayerComponent.PlayerTabs, playerId: SelectedPlayerId),
        PanelType.Encounter when SelectedEncounterId != 0 => ItemOn(PlayerComponent.EncounterPage.Tabs, encounterId: SelectedEncounterId, openEvent: PlayerComponent.EncounterPage.CurrentEvent, isFarm: IsFarmOpen),
        PanelType.Session when SelectedSessionStarted != 0 => ItemOn(PlayerComponent.SessionPage.Tabs, sessionStarted: SelectedSessionStarted),
        _ => null,
    };

    private static OpenItem ItemOn(PillTabs tabs, int playerId = 0, int encounterId = 0, EncounterEvent? openEvent = null, long sessionStarted = 0, bool isFarm = false) =>
        new(playerId, encounterId, openEvent, sessionStarted, tabs, tabs.CurrentIndex, isFarm);

    public void RestoreOpenItem(MainListMode mode)
    {
        if (!OpenItems.TryGetValue(mode, out var item) || !BelongsTo(item, mode))
        {
            HidePanel();
            return;
        }

        if (item.SessionStarted != 0)
        {
            OpenSession(item.SessionStarted);
        }
        else if (item.Event is { } encounterEvent && PlayerEncounterService.GetEncounter(encounterEvent.EncounterId) != null)
        {
            OpenEvent(encounterEvent);
        }
        else if (item.IsFarm && FarmParties.Find(item.EncounterId) is { } farm)
        {
            OpenFarm(farm);
        }
        else if (item.EncounterId != 0 && PlayerEncounterService.GetEncounter(item.EncounterId) != null)
        {
            OpenEncounter(item.EncounterId);
        }
        else if (item.PlayerId != 0 && ServiceContext.PlayerCacheService.GetPlayer(item.PlayerId) is { } player)
        {
            OpenPlayer(player);
        }
        else
        {
            HidePanel();
            return;
        }

        item.Tabs.Select(item.TabIndex);
    }

    private void RememberPlayerList() => ListLeftByPlayer = new PlayerListState(Config.PlayerListFilter, Config.SearchInput);

    public void SelectPlayer(Player player)
    {
        IsPlayerStillLoading = true;

        SetListMode(ListModeFor(player.IsYourCharacter));
        IsPlayerFromEncounter = false;
        SelectedPlayerId = player.Id;
        SelectedEncounterId = 0;
        PlayerComponent.ShowFirstTab();

        Task.Run(() => LoadPlayer(player));
    }

    private static MainListMode ListModeForEncounter(int encounterId) =>
        PlayerEncounterService.GetEncounter(encounterId) is { } encounter && (encounter.IsZoneVisit || encounter.IsHuntTrain || encounter.IsFateFarm || encounter.IsInteraction)
            ? MainListMode.Overworld
            : MainListMode.Encounters;

    private static MainListMode ListModeFor(bool isYourCharacter) =>
        isYourCharacter ? MainListMode.Characters : MainListMode.Players;

    private bool SetListMode(MainListMode mode, PlayerListState? playerList = null)
    {
        if (Config.MainListMode == mode)
        {
            return false;
        }

        RememberOpenItem();
        Config.MainListMode = mode;
        if (mode == MainListMode.Players)
        {
            ShowPlayerList(playerList ?? EveryPlayer);
        }
        else
        {
            SaveConfigAndClearCache();
        }

        return true;
    }

    private void ShowPlayerListFilter(PlayerListFilter listFilter) => ShowPlayerList(new PlayerListState(listFilter, string.Empty));

    private void ShowPlayerList(PlayerListState playerList)
    {
        Config.PlayerListFilter = playerList.Filter;
        Config.SearchInput = playerList.SearchInput;
        ServiceContext.PlayerCacheService.InvalidatePlayerGroups();
        ServiceContext.PlayerCacheService.Resort();
        SaveConfigAndClearCache();
    }

    private void SaveConfigAndClearCache()
    {
        ServiceContext.ConfigService.SaveConfig(Config);
        ClearCache();
    }

    public void OpenConfig(ConfigMenuOption configMenuOption)
    {
        Settings.Select(configMenuOption);
        ShowPanel(PanelType.Settings);
    }

    public void OpenBatchDelete(DataActionType action)
    {
        Settings.ShowBatchDelete(action);
        ShowPanel(PanelType.Settings);
    }

    public void ReloadPlayer()
    {
        Plugin.PluginLog.Verbose("Entering MainPresenter.ReloadPlayer()");
        ClearCache();
        if (SelectedPlayer == null)
        {
            return;
        }

        var player = ServiceContext.PlayerDataService.GetPlayer(SelectedPlayer.Id);
        if (player == null)
        {
            return;
        }

        LoadPlayer(player);
    }

    public void RefreshSelectedPlayer(int playerId)
    {
        if (SelectedPlayerId == playerId && ServiceContext.PlayerDataService.GetPlayer(playerId) is { } player)
        {
            Task.Run(() => LoadPlayer(player));
        }
    }

    private static void InvalidateCacheIfStale(IDictionary cache, ref long lastUpdated, ref bool isStale)
    {
        var currentTime = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        if (isStale && currentTime - lastUpdated > CacheTtl)
        {
            cache.Clear();
            lastUpdated = currentTime;
            isStale = false;
        }
    }

    private void InvalidateCacheIfSearchChanged()
    {
        if (LastSearchInput != Config.SearchInput)
        {
            ClearCacheNow();
            LastSearchInput = Config.SearchInput;
        }
    }

    private IViewWithPanel CurrentPanelView() => Config.IsWindowCombined ? Combined : PlayerList;

    private void LoadPlayer(Player player)
    {
        var loadedPlayer = PlayerViewMapper.MapPlayer(player);
        if (player.Id != SelectedPlayerId)
        {
            return;
        }

        SelectedPlayer = loadedPlayer;
        IsPlayerStillLoading = false;
    }

    private void BuildComponents()
    {
        PlayerComponent = new PlayerComponent(this);
        AddPlayerComponent = new AddPlayerComponent();
        Settings = new SettingsComponent();
    }

    private void BuildViews()
    {
        Combined = new Combined("Have We Met##Combined", Config, PlayerComponent, AddPlayerComponent, this)
        {
            IsOpen = Config is { IsWindowCombined: true, PreserveMainWindowState: true },
        };
        PanelView = new PanelView("Have We Met##PanelView", Config, PlayerComponent, AddPlayerComponent, this)
        {
            IsOpen = Config is { IsWindowCombined: false, PreserveMainWindowState: true },
        };
        PlayerList = new PlayerList("Have We Met##PlayerList", Config, this)
        {
            IsOpen = Config is { IsWindowCombined: false, PreserveMainWindowState: true },
        };

        PlayerList.OnOpenPanelView += () => PanelView.IsOpen = true;
    }

    /// <summary>
    /// Clears the cache after 1 second of delay if there was multiple clear requests before
    /// </summary>
    private void CheckDelayedCacheClear()
    {
        if (!PlayerCacheDelayedClear)
        {
            return;
        }

        if (Environment.TickCount64 < LastDelayedCacheClear)
        {
            return;
        }

        PlayerCacheDelayedClear = false;

        IsPlayerCountCacheStale = true;
        IsPlayerCacheStale = true;
        PlayerCache.Clear();
        PlayerCountCache.Clear();
    }

    #endregion

    #region Nested Classes

    private sealed record OpenItem(int PlayerId, int EncounterId, EncounterEvent? Event, long SessionStarted, PillTabs Tabs, int TabIndex, bool IsFarm);

    private sealed record PlayerListState(PlayerListFilter Filter, string SearchInput);

    #endregion
}
