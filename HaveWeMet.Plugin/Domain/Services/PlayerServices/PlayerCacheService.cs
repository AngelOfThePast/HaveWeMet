using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Timers;
using Dalamud.Interface;
using HaveWeMet.Data;
using HaveWeMet.Domain.Caches;
using HaveWeMet.Domain.Common;
using HaveWeMet.Extensions;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;
using HaveWeMet.Models.Comparers;
using Timer = System.Timers.Timer;

namespace HaveWeMet.Domain;

public class PlayerCacheService
{
    private readonly ReaderWriterLockSlim SetLock = new(LockRecursionPolicy.NoRecursion);
    private readonly PlayerCache PlayerCache = new();
    private readonly PlayerCurrentCache PlayerCurrentCache = new();
    private readonly PlayerRecentCache PlayerRecentCache = new();
    private readonly PlayerCategoryCache PlayerCategoryCache = new();
    private readonly PlayerTagCache PlayerTagCache = new();
    private Dictionary<int, Player> YourCharacters = [];
    private HashSet<ulong> YourContentIds = [];
    private readonly Timer RecentPlayerTimer;
    private IComparer<Player> Comparer = null!;
    private List<Player> DbPlayers = null!;
    private Dictionary<int, int> DbCategoryRanks = null!;
    private const long NinetyDaysInMilliseconds = 7776000000;

    public event Action? OnCacheUpdated;

    public PlayerCacheService()
    {
        RecentPlayerTimer = new Timer(30000);
        RecentPlayerTimer.Elapsed += OnRecentPlayerTimerOnElapsed;
        RecentPlayerTimer.AutoReset = true;
        RecentPlayerTimer.Start();
    }

    public void Dispose()
    {
        RecentPlayerTimer.Elapsed -= OnRecentPlayerTimerOnElapsed;
        RecentPlayerTimer.Stop();
    }

    private void OnRecentPlayerTimerOnElapsed(object? sender, ElapsedEventArgs e) => TrimRecentPlayers();

    public void TrimRecentPlayers()
    {
        var limit = Math.Max(ServiceContext.ConfigService.GetConfig().RecentPlayersLimit, 0);
        var playersBeyondLimit = PlayerRecentCache.GetExpiry().OrderByDescending(entry => entry.Value).Skip(limit);

        foreach (var entry in playersBeyondLimit)
        {
            if (!PlayerRecentCache.RemoveExpiry(entry.Key))
                continue;

            var player = PlayerCache.Get(entry.Key);
            if (player == null)
                continue;

            player.IsRecent = false;
            ServiceContext.PlayerDataService.UpdatePlayer(player);
        }
    }

    public void LoadPlayers()
    {
        SetLock.EnterWriteLock();
        try
        {
            var currentIds = PlayerCurrentCache.GetIds();
            var recentIds = PlayerRecentCache.GetIds();
            Initialize();
            CopyUnsavedProperties();
            FetchDataFromDatabase();
            PlayerCurrentCache.SetIds(currentIds);
            PlayerRecentCache.SetIds(recentIds);
            foreach (var player in DbPlayers)
            {
                player.IsCurrent = currentIds.Contains(player.Id);
                player.IsRecent = recentIds.Contains(player.Id);
                PopulateDerivedFields(player);
                AddPlayerToCaches(player);
            }
        }
        finally
        {
            SetLock.ExitWriteLock();
            OnCacheUpdated?.Invoke();
        }
    }

    public void AddPlayer(Player playerToAdd)
    {
        SetLock.EnterWriteLock();
        try
        {
            AddPlayerToCaches(playerToAdd);
        }
        finally
        {
            SetLock.ExitWriteLock();
            OnCacheUpdated?.Invoke();
        }
    }

    public void RemovePlayer(int playerIdToRemove)
    {
        SetLock.EnterWriteLock();
        try
        {
            var player = FindCachedPlayer(playerIdToRemove);
            if (player != null)
                RemovePlayerFromAllCaches(player);
        }
        finally
        {
            SetLock.ExitWriteLock();
            OnCacheUpdated?.Invoke();
        }
    }

    public void UpdatePlayer(Player playerToUpdate)
    {
        SetLock.EnterWriteLock();
        try
        {
            var existingPlayer = FindCachedPlayer(playerToUpdate.Id);
            if (existingPlayer != null)
            {
                playerToUpdate.EncounterTallies = existingPlayer.EncounterTallies;
                RemovePlayerFromAllCaches(existingPlayer);
                PopulateDerivedFields(playerToUpdate);
            }

            AddPlayerToCaches(playerToUpdate);
        }
        finally
        {
            SetLock.ExitWriteLock();
            OnCacheUpdated?.Invoke();
        }
    }

    public Player? GetPlayer(int playerId)
    {
        SetLock.EnterReadLock();
        try
        {
            return FindCachedPlayer(playerId);
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public Player? GetPlayer(ulong contentId)
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerCache.FindFirst(p => p.ContentId == contentId) ?? YourCharacters.Values.FirstOrDefault(p => p.ContentId == contentId);
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public List<Player> GetPlayers(string name, uint worldId)
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerCache.Get(p => p.Name == name && p.WorldId == worldId);
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public Player? GetPlayer(uint entityId)
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerCache.FindFirst(p => p.EntityId == entityId);
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public List<Player> GetYourCharacters()
    {
        SetLock.EnterReadLock();
        try
        {
            return YourCharacters.Values.OrderBy(character => character.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public void MarkAsYourCharacter(ulong contentId)
    {
        SetLock.EnterWriteLock();
        try
        {
            YourContentIds.Add(contentId);
        }
        finally
        {
            SetLock.ExitWriteLock();
        }
    }

    private Player? FindCachedPlayer(int playerId) => PlayerCache.Get(playerId) ?? YourCharacters.GetValueOrDefault(playerId);

    public List<Player> GetPlayers()
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerCache.GetAll();
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public List<Player> GetPlayers(Func<Player, bool> filter)
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerCache.GetAll().Where(filter).ToList();
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public void AddCategory(int categoryIdToAdd)
    {
        SetLock.EnterWriteLock();
        try
        {
            PlayerCategoryCache.AddGroup(categoryIdToAdd);
        }
        finally
        {
            SetLock.ExitWriteLock();
        }
    }

    public void AddTag(int tagIdToAdd)
    {
        SetLock.EnterWriteLock();
        try
        {
            PlayerTagCache.AddGroup(tagIdToAdd);
        }
        finally
        {
            SetLock.ExitWriteLock();
        }
    }

    public void RemoveCategory(int categoryIdToRemove)
    {
        var updatedPlayers = new List<Player>();
        SetLock.EnterWriteLock();
        try
        {
            var categoryCache = PlayerCategoryCache.GetGroup(categoryIdToRemove);
            if (categoryCache != null)
            {
                updatedPlayers.AddRange(categoryCache.Values);
                foreach (var player in updatedPlayers)
                {
                    player.AssignedCategories.RemoveAll(c => c.Id == categoryIdToRemove);
                    player.GroupLinks.RemoveAll(link => link.CategoryId == categoryIdToRemove);
                    PopulateDerivedFields(player);
                }

                PlayerCategoryCache.RemoveGroup(categoryIdToRemove);

                foreach (var player in updatedPlayers)
                {
                    RemovePlayerFromAllCaches(player);
                    AddPlayerToCaches(player);
                }

                InitializeComparer();
                ResortCache();
            }
        }
        finally
        {
            SetLock.ExitWriteLock();
            OnCacheUpdated?.Invoke();
        }
    }

    public void Resort()
    {
        SetLock.EnterWriteLock();
        try
        {
            DbCategoryRanks = ServiceContext.CategoryService.GetCategoryRanks();
            foreach (var player in PlayerCache.GetAll())
                PopulateDerivedFields(player);

            InitializeComparer();
            ResortCache();
        }
        finally
        {
            SetLock.ExitWriteLock();
            OnCacheUpdated?.Invoke();
        }
    }

    private readonly object DutyPlayerSetsLock = new();
    private HashSet<int> HighEndPlayerIds = [];
    private HashSet<int> RegularOnlyPlayerIds = [];
    private HashSet<int> ClearedPlayerIds = [];
    private long DutyPlayerSetsUpdated;
    private const long DutyPlayerSetsTtlMs = 30000;

    private readonly ExpiringValue<HashSet<ulong>> FriendContentIds = new(SocialListService.ReadFriendContentIds, DutyPlayerSetsTtlMs);

    public void InvalidatePlayerGroups()
    {
        DutyPlayerSetsUpdated = 0;
        FriendContentIds.Invalidate();
    }

    public List<Player> GetDutyPlayers(DutyPlayerGroup group, int start, int count) =>
        GetFilteredPlayers(IsInGroup(group), start, count);

    public List<Player> GetDutyPlayers(DutyPlayerGroup group, int start, int count, string name, SearchType searchType) =>
        GetFilteredPlayers(IsInGroupAndMatchesSearch(group, name, searchType), start, count);

    public int GetDutyPlayersCount(DutyPlayerGroup group) =>
        CountFilteredPlayers(IsInGroup(group));

    public int GetDutyPlayersCount(DutyPlayerGroup group, string name, SearchType searchType) =>
        CountFilteredPlayers(IsInGroupAndMatchesSearch(group, name, searchType));

    public List<Player> GetPartyPlayers(int start, int count) =>
        GetFilteredPlayers(IsInParty(), start, count);

    public List<Player> GetPartyPlayers(int start, int count, string name, SearchType searchType) =>
        GetFilteredPlayers(IsInPartyAndMatchesSearch(name, searchType), start, count);

    public int GetPartyPlayersCount() =>
        CountFilteredPlayers(IsInParty());

    public int GetPartyPlayersCount(string name, SearchType searchType) =>
        CountFilteredPlayers(IsInPartyAndMatchesSearch(name, searchType));

    public List<Player> GetFriendPlayers(int start, int count) =>
        GetFilteredPlayers(IsFriend(), start, count);

    public List<Player> GetFriendPlayers(int start, int count, string name, SearchType searchType) =>
        GetFilteredPlayers(IsFriendAndMatchesSearch(name, searchType), start, count);

    public int GetFriendPlayersCount() =>
        CountFilteredPlayers(IsFriend());

    public int GetFriendPlayersCount(string name, SearchType searchType) =>
        CountFilteredPlayers(IsFriendAndMatchesSearch(name, searchType));

    private Func<Player, bool> IsFriend()
    {
        var friendContentIds = FriendContentIds.Get();
        return player => friendContentIds.Contains(player.ContentId);
    }

    private Func<Player, bool> IsFriendAndMatchesSearch(string name, SearchType searchType)
    {
        var isFriend = IsFriend();
        var matchesSearch = PlayerSearchService.GetSearchFilter(name, searchType);
        return player => isFriend(player) && matchesSearch(player);
    }

    public List<Player> GetViewedListingPlayers(int start, int count) =>
        GetFilteredPlayers(IsInViewedListing(), start, count);

    public List<Player> GetViewedListingPlayers(int start, int count, string name, SearchType searchType) =>
        GetFilteredPlayers(IsInViewedListingAndMatchesSearch(name, searchType), start, count);

    public int GetViewedListingPlayersCount() =>
        CountFilteredPlayers(IsInViewedListing());

    public int GetViewedListingPlayersCount(string name, SearchType searchType) =>
        CountFilteredPlayers(IsInViewedListingAndMatchesSearch(name, searchType));

    private static Func<Player, bool> IsInViewedListing()
    {
        var listingContentIds = Plugin.PartyFinderWatcher.ReadViewedListingContentIds();
        return player => listingContentIds.Contains(player.ContentId);
    }

    private static Func<Player, bool> IsInViewedListingAndMatchesSearch(string name, SearchType searchType)
    {
        var isInListing = IsInViewedListing();
        var matchesSearch = PlayerSearchService.GetSearchFilter(name, searchType);
        return player => isInListing(player) && matchesSearch(player);
    }

    private static Func<Player, bool> IsInParty()
    {
        var partyContentIds = PartyRoster.ReadCurrentContentIds();
        return player => partyContentIds.Contains(player.ContentId);
    }

    private static Func<Player, bool> IsInPartyAndMatchesSearch(string name, SearchType searchType)
    {
        var isInParty = IsInParty();
        var matchesSearch = PlayerSearchService.GetSearchFilter(name, searchType);
        return player => isInParty(player) && matchesSearch(player);
    }

    private Func<Player, bool> IsInGroup(DutyPlayerGroup group)
    {
        var playerIds = GetDutyPlayerIds(group);
        return player => playerIds.Contains(player.Id);
    }

    private Func<Player, bool> IsInGroupAndMatchesSearch(DutyPlayerGroup group, string name, SearchType searchType)
    {
        var isInGroup = IsInGroup(group);
        var matchesSearch = PlayerSearchService.GetSearchFilter(name, searchType);
        return player => isInGroup(player) && matchesSearch(player);
    }

    private List<Player> GetFilteredPlayers(Func<Player, bool> filter, int start, int count)
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerCache.Get(filter, start, count);
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    private int CountFilteredPlayers(Func<Player, bool> filter)
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerCache.Count(filter);
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    private HashSet<int> GetDutyPlayerIds(DutyPlayerGroup group)
    {
        lock (DutyPlayerSetsLock)
        {
            if (DutyPlayerSetsAreStale())
                RefreshDutyPlayerSets();

            return group switch
            {
                DutyPlayerGroup.HighEnd => HighEndPlayerIds,
                DutyPlayerGroup.Regular => RegularOnlyPlayerIds,
                _ => ClearedPlayerIds,
            };
        }
    }

    private bool DutyPlayerSetsAreStale() =>
        DutyPlayerSetsUpdated == 0 || Environment.TickCount64 - DutyPlayerSetsUpdated >= DutyPlayerSetsTtlMs;

    private void RefreshDutyPlayerSets()
    {
        var highEndIds = new HashSet<int>();
        var regularIds = new HashSet<int>();
        foreach (var row in PlayerEncounterService.GetPlayerTerritories())
        {
            if (!Sheets.Locations.TryGetValue((uint)row.territory_type_id, out var location))
                continue;

            if (location.LocationType == LocationType.HighEndContent)
                highEndIds.Add(row.player_id);
            else if (location.LocationType == LocationType.Content)
                regularIds.Add(row.player_id);
        }

        HighEndPlayerIds = highEndIds;
        RegularOnlyPlayerIds = regularIds.Except(highEndIds).ToHashSet();
        ClearedPlayerIds = PlayerEncounterService.GetClearedPlayerTerritories()
            .GroupBy(row => (uint)row.territory_type_id)
            .Where(group => DutySettings.ShowsClears(group.Key))
            .SelectMany(group => group.Select(row => row.player_id))
            .ToHashSet();
        DutyPlayerSetsUpdated = Environment.TickCount64;
    }

    public List<Player> GetAllPlayers(int start, int count)
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerCache.Get(start, count);
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public List<Player> GetAllPlayers(int start, int count, string name, SearchType searchType)
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerCache.Get(PlayerSearchService.GetSearchFilter(name, searchType), start, count);
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public int GetAllPlayersCount()
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerCache.Count();
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public int GetAllPlayersCount(string name, SearchType searchType)
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerCache.Count(PlayerSearchService.GetSearchFilter(name, searchType));
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public void ReplaceOpenPlayerEncounters(IReadOnlyDictionary<int, int> replacedIds)
    {
        foreach (var player in GetCurrentPlayers())
        {
            if (replacedIds.TryGetValue(player.OpenPlayerEncounterId, out var keptId))
                player.OpenPlayerEncounterId = keptId;
        }
    }

    public List<Player> GetCurrentPlayers()
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerCurrentCache.GetAll();
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public List<Player> GetCurrentPlayers(int start, int count)
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerCurrentCache.Get(start, count);
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public List<Player> GetCurrentPlayers(int start, int count, string name, SearchType searchType)
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerCurrentCache.Get(PlayerSearchService.GetSearchFilter(name, searchType), start, count);
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public int GetCurrentPlayersCount()
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerCurrentCache.Count();
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public int GetCurrentPlayersCount(string name, SearchType searchType)
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerCurrentCache.Count(PlayerSearchService.GetSearchFilter(name, searchType));
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public List<Player> GetRecentPlayers(int start, int count)
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerRecentCache.Get(start, count);
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public List<Player> GetRecentPlayers(int start, int count, string name, SearchType searchType)
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerRecentCache.Get(PlayerSearchService.GetSearchFilter(name, searchType), start, count);
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public int GetRecentPlayersCount()
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerRecentCache.Count();
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public int GetRecentPlayersCount(string name, SearchType searchType)
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerRecentCache.Count(PlayerSearchService.GetSearchFilter(name, searchType));
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public List<Player> GetCategoryPlayers(int categoryId)
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerCategoryCache.GetGroup(categoryId)?.Values.ToList() ?? new List<Player>();
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public List<Player> GetCategoryPlayers(int categoryId, int start, int count)
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerCategoryCache.Get(categoryId, start, count);
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public List<Player> GetCategoryPlayers(int categoryId, int start, int count, string name, SearchType searchType)
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerCategoryCache.Get(categoryId, PlayerSearchService.GetSearchFilter(name, searchType), start, count);
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public int GetCategoryPlayersCount(int categoryId)
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerCategoryCache.Count(categoryId);
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public int GetCategoryPlayersCount(int categoryId, string name, SearchType searchType)
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerCategoryCache.Count(categoryId, PlayerSearchService.GetSearchFilter(name, searchType));
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public List<Player> GetTagPlayers(int tagId, int start, int count)
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerTagCache.Get(tagId, start, count);
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public List<Player> GetTagPlayers(int tagId, int start, int count, string name, SearchType searchType)
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerTagCache.Get(tagId, PlayerSearchService.GetSearchFilter(name, searchType), start, count);
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public int GetTagPlayersCount(int tagId)
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerTagCache.Count(tagId);
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public int GetTagPlayersCount(int tagId, string name, SearchType searchType)
    {
        SetLock.EnterReadLock();
        try
        {
            return PlayerTagCache.Count(tagId, PlayerSearchService.GetSearchFilter(name, searchType));
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public int GetPlayerConfigCount()
    {
        return PlayerCache.Get(p => p.PlayerConfig.Id != 0).Count;
    }

    public int GetPlayersForDeletionCount(IReadOnlyCollection<int> groupIds) => GetPlayersForDeletion(groupIds).Count;

    public int GetPlayerConfigsForDeletionCount(IReadOnlyCollection<int> groupIds) => GetPlayerConfigsForDeletion(groupIds).Count;

    public void PopulateDerivedFields(Player player)
    {
        PlayerCategoryService.SetPrimaryCategoryId(player, DbCategoryRanks);
        var colorId = PlayerConfigService.GetNameColor(player);
        var color = Sheets.UiColor.TryGetValue(colorId, out var uiColor) ? uiColor : new UiColorData();
        player.PlayerListNameColor = color.Foreground.ToVector4();
        player.ListIcons = ListIconResolver.Resolve(player);
    }

    private void ResortCache()
    {
        var filter = ServiceContext.ConfigService.GetConfig().PlayerListFilter;
        switch (filter)
        {
            case PlayerListFilter.RecentPlayers:
                PlayerRecentCache.Resort(Comparer);
                break;
            case PlayerListFilter.SelectedPartyFinder:
            case PlayerListFilter.FriendsList:
            case PlayerListFilter.CurrentParty:
            case PlayerListFilter.AllPlayers:
            case PlayerListFilter.HighEndPlayers:
            case PlayerListFilter.RegularPlayers:
            case PlayerListFilter.ClearedPlayers:
                PlayerCache.Resort(Comparer);
                break;
            case PlayerListFilter.PlayersByCategory:
                PlayerCategoryCache.Resort(Comparer);
                break;
            case PlayerListFilter.PlayersByTag:
                PlayerTagCache.Resort(Comparer);
                break;
            default:
                Plugin.PluginLog.Warning($"Invalid player list filter: {filter}");
                break;
        }
    }

    private void RemovePlayerFromAllCaches(Player playerToRemove)
    {
        YourCharacters.Remove(playerToRemove.Id);
        PlayerCache.Remove(playerToRemove);
        PlayerCurrentCache.Remove(playerToRemove);
        PlayerRecentCache.Remove(playerToRemove);
        PlayerCategoryCache.Remove(playerToRemove);
        PlayerTagCache.Remove(playerToRemove);
    }

    private void CopyUnsavedProperties()
    {
        PlayerCurrentCache.SaveIds();
        PlayerRecentCache.SaveIds();
    }

    private void FetchDataFromDatabase()
    {
        DbPlayers = RepositoryContext.PlayerRepository.GetAllPlayersWithRelations().ToList();
        EncounterTallyService.LoadAll(DbPlayers);
        DbCategoryRanks = ServiceContext.CategoryService.GetCategoryRanks();
    }

    private void Initialize()
    {
        YourCharacters = [];
        YourContentIds = LocalPlayerService.GetLocalPlayers().Select(character => character.ContentId).ToHashSet();
        InitializeComparer();
        InitializeUnsavedProperties();
        PlayerCache.Initialize(Comparer);
        PlayerCurrentCache.Initialize(Comparer);
        PlayerRecentCache.Initialize(Comparer);
        PlayerCategoryCache.Initialize(Comparer);
        PlayerTagCache.Initialize(Comparer);
    }

    private void InitializeUnsavedProperties()
    {
        PlayerCurrentCache.ClearIds();
        PlayerRecentCache.ClearIds();
    }

    private void InitializeComparer()
    {
        var categoryRanks = ServiceContext.CategoryService.GetCategoryRanks();
        var noCategoryPlacement = ServiceContext.ConfigService.GetConfig().NoCategoryPlacement;
        var noCategoryRank = 0;
        if (categoryRanks.Count != 0)
        {
            noCategoryRank = noCategoryPlacement switch
            {
                NoCategoryPlacement.Top => categoryRanks.Values.Min() - 1,
                NoCategoryPlacement.Bottom => categoryRanks.Values.Max() + 1,
                _ => 0
            };
        }
        Comparer = new PlayerComparer(ServiceContext.CategoryService.GetCategoryRanks(), noCategoryRank);
    }

    private void AddPlayerToCaches(Player player)
    {
        player.IsYourCharacter = YourContentIds.Contains(player.ContentId);
        if (player.IsYourCharacter)
        {
            YourCharacters[player.Id] = player;
            return;
        }

        PlayerCache.Add(player);
        PlayerCurrentCache.Add(player);
        PlayerRecentCache.Add(player);
        PlayerCategoryCache.Add(player);
        PlayerTagCache.Add(player);
    }

    private static bool IsInAnyGroup(Player player, IReadOnlyCollection<int> groupIds) =>
        groupIds.Count == 0 || player.AssignedCategories.Any(category => groupIds.Contains(category.Id));

    public List<Player> GetPlayersForDeletion(IReadOnlyCollection<int> groupIds)
    {
        var playersWithEncounters = RepositoryContext.PlayerEncounterRepository.GetPlayersWithEncounters();
        var currentTimeUnix = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var options = ServiceContext.ConfigService.GetConfig().PlayerDataActionOptions;
        var filterByGroup = groupIds.Count > 0;
        return PlayerCache.Get(p =>
            IsInAnyGroup(p, groupIds) &&
            (!options.KeepPlayersWithNotes || string.IsNullOrEmpty(p.Notes)) &&
            (filterByGroup || !options.KeepPlayersWithCategories || p.AssignedCategories.Count == 0) &&
            (!options.KeepPlayersWithAnySettings || p.PlayerConfig.Id == 0) &&
            (!options.KeepPlayersWithEncounters || !playersWithEncounters.Contains(p.Id)) &&
            (!options.KeepPlayersSeenInLast90Days || currentTimeUnix - p.LastSeen > NinetyDaysInMilliseconds));
    }

    public List<PlayerConfig> GetPlayerConfigsForDeletion(IReadOnlyCollection<int> groupIds)
    {
        var playersWithEncounters = RepositoryContext.PlayerEncounterRepository.GetPlayersWithEncounters();
        var currentTimeUnix = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var options = ServiceContext.ConfigService.GetConfig().PlayerSettingsDataActionOptions;
        var filterByGroup = groupIds.Count > 0;
        return PlayerCache.Get(p =>
            p.PlayerConfig.Id != 0 &&
            IsInAnyGroup(p, groupIds) &&
            (!options.KeepSettingsForPlayersWithNotes || string.IsNullOrEmpty(p.Notes)) &&
            (filterByGroup || !options.KeepSettingsForPlayersWithCategories || p.AssignedCategories.Count == 0) &&
            (!options.KeepSettingsForPlayersWithEncounters || !playersWithEncounters.Contains(p.Id)) &&
            (!options.KeepSettingsForPlayersSeenInLast90Days || currentTimeUnix - p.LastSeen > NinetyDaysInMilliseconds)).Select(p => p.PlayerConfig).ToList();
    }
}
