using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Dalamud.Interface;
using HaveWeMet.Data;
using HaveWeMet.Domain.Caches;
using HaveWeMet.Domain.Common;
using HaveWeMet.Extensions;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;
using HaveWeMet.Models.Comparers;

namespace HaveWeMet.Domain;

public class PlayerCacheService
{
    #region Fields

    private readonly ReaderWriterLockSlim SetLock = new(LockRecursionPolicy.NoRecursion);
    private readonly PlayerCache PlayerCache = new();
    private readonly PlayerCurrentCache PlayerCurrentCache = new();
    private readonly PlayerCategoryCache PlayerCategoryCache = new();
    private readonly PlayerTagCache PlayerTagCache = new();
    private Dictionary<int, Player> YourCharacters = [];
    private HashSet<ulong> YourContentIds = [];
    private IComparer<Player> Comparer = null!;
    private List<Player> DbPlayers = null!;
    private Dictionary<int, int> DbCategoryRanks = null!;
    private const long NinetyDaysInMilliseconds = 7776000000;
    public event Action? OnCacheUpdated;
    private const long PlayerSetsTtlMs = 30000;
    public const int AllFilterId = 0;
    private readonly object ContentPlayerSetsLock = new();
    private Dictionary<uint, HashSet<int>> TerritoryPlayerIds = [];
    private Dictionary<DutyCategory, HashSet<int>> CategoryPlayerIds = [];
    private Dictionary<DutyCategory, List<uint>> CategoryDuties = [];
    private Dictionary<int, Dictionary<DutyCategory, int>> PlayerContentCounts = [];
    private long ContentPlayerSetsUpdated;
    private readonly ExpiringValue<Dictionary<SocialListType, HashSet<ulong>>> SocialListContentIds = new(SocialListService.ReadSocialListContentIds, PlayerSetsTtlMs);
    private readonly ExpiringValue<List<PlayerListFilter>> UsedMarkLists;

    #endregion

    #region Constructors

    public PlayerCacheService()
    {
        UsedMarkLists = new ExpiringValue<List<PlayerListFilter>>(ReadUsedMarkLists, PlayerSetsTtlMs);
    }

    #endregion

    #region Methods

    public void LoadPlayers()
    {
        SetLock.EnterWriteLock();
        try
        {
            var currentIds = PlayerCurrentCache.GetIds();
            Initialize();
            CopyUnsavedProperties();
            FetchDataFromDatabase();
            PlayerCurrentCache.SetIds(currentIds);
            foreach (var player in DbPlayers)
            {
                player.IsCurrent = currentIds.Contains(player.Id);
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
            {
                RemovePlayerFromAllCaches(player);
            }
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
            {
                PopulateDerivedFields(player);
            }

            InitializeComparer();
            ResortCache();
        }
        finally
        {
            SetLock.ExitWriteLock();
            OnCacheUpdated?.Invoke();
        }
    }

    public void InvalidatePlayerGroups()
    {
        ContentPlayerSetsUpdated = 0;
        SocialListContentIds.Invalidate();
        PlayerMarks.Invalidate();
        UsedMarkLists.Invalidate();
    }

    public List<PlayerListFilter> GetUsedMarkLists() => UsedMarkLists.Get();

    private List<PlayerListFilter> ReadUsedMarkLists() =>
        PlayerMarks.Lists.Where(list => CountFilteredPlayers(PlayerMarks.IsListedIn(list)) > 0).ToList();

    public List<Player> GetMarkedPlayers(PlayerListFilter list, uint markerId, int start, int count, string name, SearchType searchType) =>
        GetFilteredPlayers(AndMatchesSearch(PlayerMarks.IsListedIn(list, markerId), name, searchType), start, count);

    public int GetMarkedPlayersCount(PlayerListFilter list, uint markerId, string name, SearchType searchType) =>
        CountFilteredPlayers(AndMatchesSearch(PlayerMarks.IsListedIn(list, markerId), name, searchType));

    public List<Player> GetRecentPlayers(int start, int count, string name, SearchType searchType) =>
        GetPlayers(MatchesListSearch(name, searchType))
            .OrderByDescending(player => player.IsCurrent)
            .ThenByDescending(player => player.LastSeen)
            .Skip(start)
            .Take(count)
            .ToList();

    public int GetRecentPlayersCount(string name, SearchType searchType) =>
        CountFilteredPlayers(MatchesListSearch(name, searchType));

    public List<Player> GetMostSeenPlayers(int start, int count, string name, SearchType searchType) =>
        GetPlayers(MatchesListSearch(name, searchType))
            .OrderByDescending(TimesSeen.Meetings)
            .ThenByDescending(player => player.LastSeen)
            .Skip(start)
            .Take(count)
            .ToList();

    public List<Player> GetContentPlayers(DutyCategory category, uint territoryId, int start, int count, string name, SearchType searchType) =>
        GetFilteredPlayers(AndMatchesSearch(IsInContent(category, territoryId), name, searchType), start, count);

    public int GetContentPlayersCount(DutyCategory category, uint territoryId, string name, SearchType searchType) =>
        CountFilteredPlayers(AndMatchesSearch(IsInContent(category, territoryId), name, searchType));

    public List<Player> GetSocialListPlayers(SocialListType listType, int start, int count, string name, SearchType searchType) =>
        GetFilteredPlayers(AndMatchesSearch(IsInSocialList(listType), name, searchType), start, count);

    public int GetSocialListPlayersCount(SocialListType listType, string name, SearchType searchType) =>
        CountFilteredPlayers(AndMatchesSearch(IsInSocialList(listType), name, searchType));

    public List<DutyCategory> GetContentCategories()
    {
        lock (ContentPlayerSetsLock)
        {
            RefreshContentPlayerSetsIfStale();
            return CategoryDuties.Keys.Order().ToList();
        }
    }

    public List<uint> GetContentDuties(DutyCategory category)
    {
        lock (ContentPlayerSetsLock)
        {
            RefreshContentPlayerSetsIfStale();
            return CategoryDuties.GetValueOrDefault(category) ?? [];
        }
    }

    public List<SocialListType> GetSocialListTypes() =>
        SocialListContentIds.Get().Keys.Order().ToList();

    private static Func<Player, bool> MatchesListSearch(string name, SearchType searchType)
    {
        var matchesSearch = PlayerSearchService.GetSearchFilter(name, searchType);
        var isKept = PlayerListHiding.Keeps();
        return player => matchesSearch(player) && isKept(player);
    }

    public Dictionary<int, Dictionary<DutyCategory, int>> GetPlayerContentCounts()
    {
        lock (ContentPlayerSetsLock)
        {
            RefreshContentPlayerSetsIfStale();
            return PlayerContentCounts;
        }
    }

    private static Func<Player, bool> AndMatchesSearch(Func<Player, bool> filter, string name, SearchType searchType)
    {
        var matchesSearch = MatchesListSearch(name, searchType);
        return player => filter(player) && matchesSearch(player);
    }

    private Func<Player, bool> IsInContent(DutyCategory category, uint territoryId)
    {
        var playerIds = ContentPlayerIds(category, territoryId);
        return player => playerIds.Contains(player.Id);
    }

    private HashSet<int> ContentPlayerIds(DutyCategory category, uint territoryId)
    {
        lock (ContentPlayerSetsLock)
        {
            RefreshContentPlayerSetsIfStale();
            var playerIds = territoryId == 0 ? CategoryPlayerIds.GetValueOrDefault(category) : TerritoryPlayerIds.GetValueOrDefault(territoryId);
            return playerIds ?? [];
        }
    }

    private void RefreshContentPlayerSetsIfStale()
    {
        if (ContentPlayerSetsUpdated != 0 && Environment.TickCount64 - ContentPlayerSetsUpdated < PlayerSetsTtlMs)
        {
            return;
        }

        var territoryPlayerIds = new Dictionary<uint, HashSet<int>>();
        var territoryRows = PlayerEncounterService.GetPlayerTerritories().ToList();
        foreach (var row in territoryRows)
        {
            var territoryId = (uint)row.territory_type_id;
            if (!territoryPlayerIds.TryGetValue(territoryId, out var playerIds))
            {
                territoryPlayerIds[territoryId] = playerIds = [];
            }

            playerIds.Add(row.player_id);
        }

        var dutiesByCategory = territoryPlayerIds.Keys
            .GroupBy(DutyCategories.Of)
            .Where(group => group.Key != DutyCategory.Other)
            .ToList();
        TerritoryPlayerIds = territoryPlayerIds;
        CategoryDuties = dutiesByCategory.ToDictionary(group => group.Key, group => group.OrderBy(DutyCategories.FinderOrder).ToList());
        CategoryPlayerIds = dutiesByCategory.ToDictionary(group => group.Key, group => group.SelectMany(territoryId => territoryPlayerIds[territoryId]).ToHashSet());
        PlayerContentCounts = ReadPlayerContentCounts(territoryRows);
        ContentPlayerSetsUpdated = Environment.TickCount64;
    }

    private static Dictionary<int, Dictionary<DutyCategory, int>> ReadPlayerContentCounts(List<PlayerTerritoryRow> territoryRows)
    {
        var playerCounts = new Dictionary<int, Dictionary<DutyCategory, int>>();
        foreach (var row in territoryRows)
        {
            var category = DutyCategories.Of((uint)row.territory_type_id);
            if (category != DutyCategory.Other)
            {
                AddPlayerCount(playerCounts, row.player_id, category, (int)row.encounter_count);
            }
        }

        foreach (var repeat in FarmParties.AllRepeats)
        {
            var category = DutyCategories.Of(repeat.TerritoryId);
            if (category != DutyCategory.Other)
            {
                AddPlayerCount(playerCounts, repeat.PlayerId, category, -repeat.Count);
            }
        }

        foreach (var (playerId, count) in PlayerEncounterService.GetHuntPlayerCounts())
        {
            AddPlayerCount(playerCounts, playerId, DutyCategory.HuntTrain, count);
        }

        foreach (var (playerId, count) in PlayerEncounterService.GetFatePlayerCounts())
        {
            AddPlayerCount(playerCounts, playerId, DutyCategory.Fate, count);
        }

        foreach (var (playerId, visits) in RepositoryContext.InteractionRepository.GetVisitCounts())
        {
            AddPlayerCount(playerCounts, playerId, DutyCategory.Interaction, visits);
        }

        return playerCounts;
    }

    private static void AddPlayerCount(Dictionary<int, Dictionary<DutyCategory, int>> playerCounts, int playerId, DutyCategory category, int count)
    {
        if (!playerCounts.TryGetValue(playerId, out var counts))
        {
            playerCounts[playerId] = counts = [];
        }

        counts[category] = counts.GetValueOrDefault(category) + count;
    }

    private Func<Player, bool> IsInSocialList(SocialListType listType)
    {
        var lists = SocialListContentIds.Get();
        var contentIds = listType == SocialListType.None
            ? lists.Values.SelectMany(ids => ids).ToHashSet()
            : lists.GetValueOrDefault(listType) ?? [];
        return player => contentIds.Contains(player.ContentId);
    }

    public List<Player> GetPartyPlayers(int start, int count) =>
        GetFilteredPlayers(IsInParty(), start, count);

    public List<Player> GetPartyPlayers(int start, int count, string name, SearchType searchType) =>
        GetFilteredPlayers(IsInPartyAndMatchesSearch(name, searchType), start, count);

    public int GetPartyPlayersCount() =>
        CountFilteredPlayers(IsInParty());

    public int GetPartyPlayersCount(string name, SearchType searchType) =>
        CountFilteredPlayers(IsInPartyAndMatchesSearch(name, searchType));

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
            return PlayerCache.Get(MatchesListSearch(name, searchType), start, count);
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
            return PlayerCache.Count(MatchesListSearch(name, searchType));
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
            {
                player.OpenPlayerEncounterId = keptId;
            }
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
            return PlayerCurrentCache.Get(MatchesListSearch(name, searchType), start, count);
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
            return PlayerCurrentCache.Count(MatchesListSearch(name, searchType));
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    private List<Player> GetPlayersByGroupOrder(Func<Player, bool> filter, int start, int count)
    {
        var ranks = ServiceContext.CategoryService.GetCategoryRanks();
        return GetFilteredPlayers(filter, 0, int.MaxValue)
            .OrderBy(player => ranks.GetValueOrDefault(player.PrimaryCategoryId, int.MaxValue))
            .Skip(start)
            .Take(count)
            .ToList();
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
        if (categoryId == AllFilterId)
        {
            return GetPlayersByGroupOrder(PlayerMarks.HasAnyGroup, start, count);
        }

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
        if (categoryId == AllFilterId)
        {
            return GetPlayersByGroupOrder(AndMatchesSearch(PlayerMarks.HasAnyGroup, name, searchType), start, count);
        }

        SetLock.EnterReadLock();
        try
        {
            return PlayerCategoryCache.Get(categoryId, MatchesListSearch(name, searchType), start, count);
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public int GetCategoryPlayersCount(int categoryId)
    {
        if (categoryId == AllFilterId)
        {
            return CountFilteredPlayers(PlayerMarks.HasAnyGroup);
        }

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
        if (categoryId == AllFilterId)
        {
            return CountFilteredPlayers(AndMatchesSearch(PlayerMarks.HasAnyGroup, name, searchType));
        }

        SetLock.EnterReadLock();
        try
        {
            return PlayerCategoryCache.Count(categoryId, MatchesListSearch(name, searchType));
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public List<Player> GetTagPlayers(int tagId, int start, int count)
    {
        if (tagId == AllFilterId)
        {
            return GetFilteredPlayers(PlayerMarks.HasYourTag, start, count);
        }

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
        if (tagId == AllFilterId)
        {
            return GetFilteredPlayers(AndMatchesSearch(PlayerMarks.HasYourTag, name, searchType), start, count);
        }

        SetLock.EnterReadLock();
        try
        {
            return PlayerTagCache.Get(tagId, MatchesListSearch(name, searchType), start, count);
        }
        finally
        {
            SetLock.ExitReadLock();
        }
    }

    public int GetTagPlayersCount(int tagId)
    {
        if (tagId == AllFilterId)
        {
            return CountFilteredPlayers(PlayerMarks.HasYourTag);
        }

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
        if (tagId == AllFilterId)
        {
            return CountFilteredPlayers(AndMatchesSearch(PlayerMarks.HasYourTag, name, searchType));
        }

        SetLock.EnterReadLock();
        try
        {
            return PlayerTagCache.Count(tagId, MatchesListSearch(name, searchType));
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
            case PlayerListFilter.SelectedPartyFinder:
            case PlayerListFilter.RecentPlayers:
            case PlayerListFilter.MostSeenPlayers:
            case PlayerListFilter.PlayersByContentType:
            case PlayerListFilter.PlayersBySocialList:
            case PlayerListFilter.CurrentParty:
            case PlayerListFilter.MarkedPlayers:
            case PlayerListFilter.PlayersByMarker:
            case PlayerListFilter.PlayersWithNotes:
            case PlayerListFilter.PinnedPlayers:
            case PlayerListFilter.FavoriteRunPlayers:
            case PlayerListFilter.HatedRunPlayers:
            case PlayerListFilter.AllPlayers:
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
        PlayerCategoryCache.Remove(playerToRemove);
        PlayerTagCache.Remove(playerToRemove);
    }

    private void CopyUnsavedProperties()
    {
        PlayerCurrentCache.SaveIds();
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
        PlayerCategoryCache.Initialize(Comparer);
        PlayerTagCache.Initialize(Comparer);
    }

    private void InitializeUnsavedProperties()
    {
        PlayerCurrentCache.ClearIds();
    }

    private void InitializeComparer() =>
        Comparer = new PlayerComparer(ServiceContext.ConfigService.GetConfig().PlayerSortOrder);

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

    #endregion
}
