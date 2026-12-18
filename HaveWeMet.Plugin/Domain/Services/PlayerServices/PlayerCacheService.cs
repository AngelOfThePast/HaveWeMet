using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using Dalamud.Interface;

namespace HaveWeMet;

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
        this.UsedMarkLists = new ExpiringValue<List<PlayerListFilter>>(this.ReadUsedMarkLists, PlayerSetsTtlMs);
    }

    #endregion

    #region Methods

    public void LoadPlayers()
    {
        this.SetLock.EnterWriteLock();
        try
        {
            var currentIds = this.PlayerCurrentCache.GetIds();
            this.Initialize();
            this.CopyUnsavedProperties();
            this.FetchDataFromDatabase();
            this.PlayerCurrentCache.SetIds(currentIds);
            foreach (var player in this.DbPlayers)
            {
                player.IsCurrent = currentIds.Contains(player.Id);
                this.PopulateDerivedFields(player);
                this.AddPlayerToCaches(player);
            }
        }
        finally
        {
            this.SetLock.ExitWriteLock();
            this.OnCacheUpdated?.Invoke();
        }
    }

    public void AddPlayer(Player playerToAdd)
    {
        this.SetLock.EnterWriteLock();
        try
        {
            this.AddPlayerToCaches(playerToAdd);
        }
        finally
        {
            this.SetLock.ExitWriteLock();
            this.OnCacheUpdated?.Invoke();
        }
    }

    public void RemovePlayer(int playerIdToRemove)
    {
        this.SetLock.EnterWriteLock();
        try
        {
            var player = this.FindCachedPlayer(playerIdToRemove);
            if (player != null)
            {
                this.RemovePlayerFromAllCaches(player);
            }
        }
        finally
        {
            this.SetLock.ExitWriteLock();
            this.OnCacheUpdated?.Invoke();
        }
    }

    public void UpdatePlayer(Player playerToUpdate)
    {
        this.SetLock.EnterWriteLock();
        try
        {
            var existingPlayer = this.FindCachedPlayer(playerToUpdate.Id);
            if (existingPlayer != null)
            {
                playerToUpdate.EncounterTallies = existingPlayer.EncounterTallies;
                this.RemovePlayerFromAllCaches(existingPlayer);
                this.PopulateDerivedFields(playerToUpdate);
            }

            this.AddPlayerToCaches(playerToUpdate);
        }
        finally
        {
            this.SetLock.ExitWriteLock();
            this.OnCacheUpdated?.Invoke();
        }
    }

    public Player? GetPlayer(int playerId)
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.FindCachedPlayer(playerId);
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public Player? GetPlayer(ulong contentId)
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCache.FindFirst(p => p.ContentId == contentId) ?? this.YourCharacters.Values.FirstOrDefault(p => p.ContentId == contentId);
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public List<Player> GetPlayers(string name, uint worldId)
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCache.Get(p => p.Name == name && p.WorldId == worldId);
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public Player? GetPlayer(uint entityId)
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCache.FindFirst(p => p.EntityId == entityId);
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public List<Player> GetYourCharacters()
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.YourCharacters.Values.OrderBy(character => character.Name, StringComparer.OrdinalIgnoreCase).ToList();
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public void MarkAsYourCharacter(ulong contentId)
    {
        this.SetLock.EnterWriteLock();
        try
        {
            this.YourContentIds.Add(contentId);
        }
        finally
        {
            this.SetLock.ExitWriteLock();
        }
    }

    private Player? FindCachedPlayer(int playerId) => this.PlayerCache.Get(playerId) ?? this.YourCharacters.GetValueOrDefault(playerId);

    public List<Player> GetPlayers()
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCache.GetAll();
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public List<Player> GetPlayers(Func<Player, bool> filter)
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCache.GetAll().Where(filter).ToList();
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public void AddCategory(int categoryIdToAdd)
    {
        this.SetLock.EnterWriteLock();
        try
        {
            this.PlayerCategoryCache.AddGroup(categoryIdToAdd);
        }
        finally
        {
            this.SetLock.ExitWriteLock();
        }
    }

    public void AddTag(int tagIdToAdd)
    {
        this.SetLock.EnterWriteLock();
        try
        {
            this.PlayerTagCache.AddGroup(tagIdToAdd);
        }
        finally
        {
            this.SetLock.ExitWriteLock();
        }
    }

    public void RemoveCategory(int categoryIdToRemove)
    {
        var updatedPlayers = new List<Player>();
        this.SetLock.EnterWriteLock();
        try
        {
            var categoryCache = this.PlayerCategoryCache.GetGroup(categoryIdToRemove);
            if (categoryCache != null)
            {
                updatedPlayers.AddRange(categoryCache.Values);
                foreach (var player in updatedPlayers)
                {
                    player.AssignedCategories.RemoveAll(c => c.Id == categoryIdToRemove);
                    player.GroupLinks.RemoveAll(link => link.CategoryId == categoryIdToRemove);
                    this.PopulateDerivedFields(player);
                }

                this.PlayerCategoryCache.RemoveGroup(categoryIdToRemove);

                foreach (var player in updatedPlayers)
                {
                    this.RemovePlayerFromAllCaches(player);
                    this.AddPlayerToCaches(player);
                }

                this.InitializeComparer();
                this.ResortCache();
            }
        }
        finally
        {
            this.SetLock.ExitWriteLock();
            this.OnCacheUpdated?.Invoke();
        }
    }

    public void Resort()
    {
        this.SetLock.EnterWriteLock();
        try
        {
            this.DbCategoryRanks = ServiceContext.CategoryService.GetCategoryRanks();
            foreach (var player in this.PlayerCache.GetAll())
            {
                this.PopulateDerivedFields(player);
            }

            this.InitializeComparer();
            this.ResortCache();
        }
        finally
        {
            this.SetLock.ExitWriteLock();
            this.OnCacheUpdated?.Invoke();
        }
    }

    public void InvalidatePlayerGroups()
    {
        this.ContentPlayerSetsUpdated = 0;
        this.SocialListContentIds.Invalidate();
        PlayerMarks.Invalidate();
        this.UsedMarkLists.Invalidate();
    }

    public List<PlayerListFilter> GetUsedMarkLists() => this.UsedMarkLists.Get();

    private List<PlayerListFilter> ReadUsedMarkLists() =>
        PlayerMarks.Lists.Where(list => this.CountFilteredPlayers(PlayerMarks.IsListedIn(list)) > 0).ToList();

    public List<Player> GetMarkedPlayers(PlayerListFilter list, uint markerId, int start, int count, string name, SearchType searchType) =>
        this.GetFilteredPlayers(AndMatchesSearch(PlayerMarks.IsListedIn(list, markerId), name, searchType), start, count);

    public int GetMarkedPlayersCount(PlayerListFilter list, uint markerId, string name, SearchType searchType) =>
        this.CountFilteredPlayers(AndMatchesSearch(PlayerMarks.IsListedIn(list, markerId), name, searchType));

    public List<Player> GetRecentPlayers(int start, int count, string name, SearchType searchType) =>
        this.GetPlayers(MatchesListSearch(name, searchType))
            .OrderByDescending(player => player.IsCurrent)
            .ThenByDescending(player => player.LastSeen)
            .Skip(start)
            .Take(count)
            .ToList();

    public int GetRecentPlayersCount(string name, SearchType searchType) =>
        this.CountFilteredPlayers(MatchesListSearch(name, searchType));

    public List<Player> GetMostSeenPlayers(int start, int count, string name, SearchType searchType) =>
        this.GetPlayers(MatchesListSearch(name, searchType))
            .OrderByDescending(TimesSeen.Meetings)
            .ThenByDescending(player => player.LastSeen)
            .Skip(start)
            .Take(count)
            .ToList();

    public List<Player> GetContentPlayers(DutyCategory category, uint territoryId, int start, int count, string name, SearchType searchType) =>
        this.GetFilteredPlayers(AndMatchesSearch(this.IsInContent(category, territoryId), name, searchType), start, count);

    public int GetContentPlayersCount(DutyCategory category, uint territoryId, string name, SearchType searchType) =>
        this.CountFilteredPlayers(AndMatchesSearch(this.IsInContent(category, territoryId), name, searchType));

    public List<Player> GetSocialListPlayers(SocialListType listType, int start, int count, string name, SearchType searchType) =>
        this.GetFilteredPlayers(AndMatchesSearch(this.IsInSocialList(listType), name, searchType), start, count);

    public int GetSocialListPlayersCount(SocialListType listType, string name, SearchType searchType) =>
        this.CountFilteredPlayers(AndMatchesSearch(this.IsInSocialList(listType), name, searchType));

    public List<DutyCategory> GetContentCategories()
    {
        lock (this.ContentPlayerSetsLock)
        {
            this.RefreshContentPlayerSetsIfStale();
            return this.CategoryDuties.Keys.Order().ToList();
        }
    }

    public List<uint> GetContentDuties(DutyCategory category)
    {
        lock (this.ContentPlayerSetsLock)
        {
            this.RefreshContentPlayerSetsIfStale();
            return this.CategoryDuties.GetValueOrDefault(category) ?? [];
        }
    }

    public List<SocialListType> GetSocialListTypes() =>
        this.SocialListContentIds.Get().Keys.Order().ToList();

    private static Func<Player, bool> MatchesListSearch(string name, SearchType searchType)
    {
        var matchesSearch = PlayerSearchService.GetSearchFilter(name, searchType);
        var isKept = PlayerListHiding.Keeps();
        return player => matchesSearch(player) && isKept(player);
    }

    public Dictionary<int, Dictionary<DutyCategory, int>> GetPlayerContentCounts()
    {
        lock (this.ContentPlayerSetsLock)
        {
            this.RefreshContentPlayerSetsIfStale();
            return this.PlayerContentCounts;
        }
    }

    private static Func<Player, bool> AndMatchesSearch(Func<Player, bool> filter, string name, SearchType searchType)
    {
        var matchesSearch = MatchesListSearch(name, searchType);
        return player => filter(player) && matchesSearch(player);
    }

    private Func<Player, bool> IsInContent(DutyCategory category, uint territoryId)
    {
        var playerIds = this.ContentPlayerIds(category, territoryId);
        return player => playerIds.Contains(player.Id);
    }

    private HashSet<int> ContentPlayerIds(DutyCategory category, uint territoryId)
    {
        lock (this.ContentPlayerSetsLock)
        {
            this.RefreshContentPlayerSetsIfStale();
            var playerIds = territoryId == 0 ? this.CategoryPlayerIds.GetValueOrDefault(category) : this.TerritoryPlayerIds.GetValueOrDefault(territoryId);
            return playerIds ?? [];
        }
    }

    private void RefreshContentPlayerSetsIfStale()
    {
        if (this.ContentPlayerSetsUpdated != 0 && Environment.TickCount64 - this.ContentPlayerSetsUpdated < PlayerSetsTtlMs)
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
        this.TerritoryPlayerIds = territoryPlayerIds;
        this.CategoryDuties = dutiesByCategory.ToDictionary(group => group.Key, group => group.OrderBy(DutyCategories.FinderOrder).ToList());
        this.CategoryPlayerIds = dutiesByCategory.ToDictionary(group => group.Key, group => group.SelectMany(territoryId => territoryPlayerIds[territoryId]).ToHashSet());
        this.PlayerContentCounts = ReadPlayerContentCounts(territoryRows);
        this.ContentPlayerSetsUpdated = Environment.TickCount64;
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
        var lists = this.SocialListContentIds.Get();
        var contentIds = listType == SocialListType.None
            ? lists.Values.SelectMany(ids => ids).ToHashSet()
            : lists.GetValueOrDefault(listType) ?? [];
        return player => contentIds.Contains(player.ContentId);
    }

    public List<Player> GetPartyPlayers(int start, int count) =>
        this.GetFilteredPlayers(IsInParty(), start, count);

    public List<Player> GetPartyPlayers(int start, int count, string name, SearchType searchType) =>
        this.GetFilteredPlayers(IsInPartyAndMatchesSearch(name, searchType), start, count);

    public int GetPartyPlayersCount() =>
        this.CountFilteredPlayers(IsInParty());

    public int GetPartyPlayersCount(string name, SearchType searchType) =>
        this.CountFilteredPlayers(IsInPartyAndMatchesSearch(name, searchType));

    public List<Player> GetViewedListingPlayers(int start, int count) =>
        this.GetFilteredPlayers(IsInViewedListing(), start, count);

    public List<Player> GetViewedListingPlayers(int start, int count, string name, SearchType searchType) =>
        this.GetFilteredPlayers(IsInViewedListingAndMatchesSearch(name, searchType), start, count);

    public int GetViewedListingPlayersCount() =>
        this.CountFilteredPlayers(IsInViewedListing());

    public int GetViewedListingPlayersCount(string name, SearchType searchType) =>
        this.CountFilteredPlayers(IsInViewedListingAndMatchesSearch(name, searchType));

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
        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCache.Get(filter, start, count);
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    private int CountFilteredPlayers(Func<Player, bool> filter)
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCache.Count(filter);
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public List<Player> GetAllPlayers(int start, int count)
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCache.Get(start, count);
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public List<Player> GetAllPlayers(int start, int count, string name, SearchType searchType)
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCache.Get(MatchesListSearch(name, searchType), start, count);
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public int GetAllPlayersCount()
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCache.Count();
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public int GetAllPlayersCount(string name, SearchType searchType)
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCache.Count(MatchesListSearch(name, searchType));
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public void ReplaceOpenPlayerEncounters(IReadOnlyDictionary<int, int> replacedIds)
    {
        foreach (var player in this.GetCurrentPlayers())
        {
            if (replacedIds.TryGetValue(player.OpenPlayerEncounterId, out var keptId))
            {
                player.OpenPlayerEncounterId = keptId;
            }
        }
    }

    public List<Player> GetCurrentPlayers()
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCurrentCache.GetAll();
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public List<Player> GetCurrentPlayers(int start, int count)
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCurrentCache.Get(start, count);
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public List<Player> GetCurrentPlayers(int start, int count, string name, SearchType searchType)
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCurrentCache.Get(MatchesListSearch(name, searchType), start, count);
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public int GetCurrentPlayersCount()
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCurrentCache.Count();
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public int GetCurrentPlayersCount(string name, SearchType searchType)
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCurrentCache.Count(MatchesListSearch(name, searchType));
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    private List<Player> GetPlayersByGroupOrder(Func<Player, bool> filter, int start, int count)
    {
        var ranks = ServiceContext.CategoryService.GetCategoryRanks();
        return this.GetFilteredPlayers(filter, 0, int.MaxValue)
            .OrderBy(player => ranks.GetValueOrDefault(player.PrimaryCategoryId, int.MaxValue))
            .Skip(start)
            .Take(count)
            .ToList();
    }

    public List<Player> GetCategoryPlayers(int categoryId)
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCategoryCache.GetGroup(categoryId)?.Values.ToList() ?? new List<Player>();
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public List<Player> GetCategoryPlayers(int categoryId, int start, int count)
    {
        if (categoryId == AllFilterId)
        {
            return this.GetPlayersByGroupOrder(PlayerMarks.HasAnyGroup, start, count);
        }

        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCategoryCache.Get(categoryId, start, count);
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public List<Player> GetCategoryPlayers(int categoryId, int start, int count, string name, SearchType searchType)
    {
        if (categoryId == AllFilterId)
        {
            return this.GetPlayersByGroupOrder(AndMatchesSearch(PlayerMarks.HasAnyGroup, name, searchType), start, count);
        }

        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCategoryCache.Get(categoryId, MatchesListSearch(name, searchType), start, count);
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public int GetCategoryPlayersCount(int categoryId)
    {
        if (categoryId == AllFilterId)
        {
            return this.CountFilteredPlayers(PlayerMarks.HasAnyGroup);
        }

        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCategoryCache.Count(categoryId);
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public int GetCategoryPlayersCount(int categoryId, string name, SearchType searchType)
    {
        if (categoryId == AllFilterId)
        {
            return this.CountFilteredPlayers(AndMatchesSearch(PlayerMarks.HasAnyGroup, name, searchType));
        }

        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCategoryCache.Count(categoryId, MatchesListSearch(name, searchType));
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public List<Player> GetTagPlayers(int tagId, int start, int count)
    {
        if (tagId == AllFilterId)
        {
            return this.GetFilteredPlayers(PlayerMarks.HasYourTag, start, count);
        }

        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerTagCache.Get(tagId, start, count);
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public List<Player> GetTagPlayers(int tagId, int start, int count, string name, SearchType searchType)
    {
        if (tagId == AllFilterId)
        {
            return this.GetFilteredPlayers(AndMatchesSearch(PlayerMarks.HasYourTag, name, searchType), start, count);
        }

        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerTagCache.Get(tagId, MatchesListSearch(name, searchType), start, count);
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public int GetTagPlayersCount(int tagId)
    {
        if (tagId == AllFilterId)
        {
            return this.CountFilteredPlayers(PlayerMarks.HasYourTag);
        }

        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerTagCache.Count(tagId);
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public int GetTagPlayersCount(int tagId, string name, SearchType searchType)
    {
        if (tagId == AllFilterId)
        {
            return this.CountFilteredPlayers(AndMatchesSearch(PlayerMarks.HasYourTag, name, searchType));
        }

        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerTagCache.Count(tagId, MatchesListSearch(name, searchType));
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public int GetPlayerConfigCount()
    {
        return this.PlayerCache.Get(p => p.PlayerConfig.Id != 0).Count;
    }

    public int GetPlayersForDeletionCount(IReadOnlyCollection<int> groupIds) => this.GetPlayersForDeletion(groupIds).Count;

    public int GetPlayerConfigsForDeletionCount(IReadOnlyCollection<int> groupIds) => this.GetPlayerConfigsForDeletion(groupIds).Count;

    public void PopulateDerivedFields(Player player)
    {
        PlayerCategoryService.SetPrimaryCategoryId(player, this.DbCategoryRanks);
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
                this.PlayerCache.Resort(this.Comparer);
                break;
            case PlayerListFilter.PlayersByCategory:
                this.PlayerCategoryCache.Resort(this.Comparer);
                break;
            case PlayerListFilter.PlayersByTag:
                this.PlayerTagCache.Resort(this.Comparer);
                break;
            default:
                Plugin.PluginLog.Warning($"Invalid player list filter: {filter}");
                break;
        }
    }

    private void RemovePlayerFromAllCaches(Player playerToRemove)
    {
        this.YourCharacters.Remove(playerToRemove.Id);
        this.PlayerCache.Remove(playerToRemove);
        this.PlayerCurrentCache.Remove(playerToRemove);
        this.PlayerCategoryCache.Remove(playerToRemove);
        this.PlayerTagCache.Remove(playerToRemove);
    }

    private void CopyUnsavedProperties()
    {
        this.PlayerCurrentCache.SaveIds();
    }

    private void FetchDataFromDatabase()
    {
        this.DbPlayers = RepositoryContext.PlayerRepository.GetAllPlayersWithRelations().ToList();
        EncounterTallyService.LoadAll(this.DbPlayers);
        this.DbCategoryRanks = ServiceContext.CategoryService.GetCategoryRanks();
    }

    private void Initialize()
    {
        this.YourCharacters = [];
        this.YourContentIds = LocalPlayerService.GetLocalPlayers().Select(character => character.ContentId).ToHashSet();
        this.InitializeComparer();
        this.InitializeUnsavedProperties();
        this.PlayerCache.Initialize(this.Comparer);
        this.PlayerCurrentCache.Initialize(this.Comparer);
        this.PlayerCategoryCache.Initialize(this.Comparer);
        this.PlayerTagCache.Initialize(this.Comparer);
    }

    private void InitializeUnsavedProperties()
    {
        this.PlayerCurrentCache.ClearIds();
    }

    private void InitializeComparer() =>
        this.Comparer = new PlayerComparer(ServiceContext.ConfigService.GetConfig().PlayerSortOrder);

    private void AddPlayerToCaches(Player player)
    {
        player.IsYourCharacter = this.YourContentIds.Contains(player.ContentId);
        if (player.IsYourCharacter)
        {
            this.YourCharacters[player.Id] = player;
            return;
        }

        this.PlayerCache.Add(player);
        this.PlayerCurrentCache.Add(player);
        this.PlayerCategoryCache.Add(player);
        this.PlayerTagCache.Add(player);
    }

    private static bool IsInAnyGroup(Player player, IReadOnlyCollection<int> groupIds) =>
        groupIds.Count == 0 || player.AssignedCategories.Any(category => groupIds.Contains(category.Id));

    public List<Player> GetPlayersForDeletion(IReadOnlyCollection<int> groupIds)
    {
        var playersWithEncounters = RepositoryContext.PlayerEncounterRepository.GetPlayersWithEncounters();
        var currentTimeUnix = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var options = ServiceContext.ConfigService.GetConfig().PlayerDataActionOptions;
        var filterByGroup = groupIds.Count > 0;
        return this.PlayerCache.Get(p =>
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
        return this.PlayerCache.Get(p =>
            p.PlayerConfig.Id != 0 &&
            IsInAnyGroup(p, groupIds) &&
            (!options.KeepSettingsForPlayersWithNotes || string.IsNullOrEmpty(p.Notes)) &&
            (filterByGroup || !options.KeepSettingsForPlayersWithCategories || p.AssignedCategories.Count == 0) &&
            (!options.KeepSettingsForPlayersWithEncounters || !playersWithEncounters.Contains(p.Id)) &&
            (!options.KeepSettingsForPlayersSeenInLast90Days || currentTimeUnix - p.LastSeen > NinetyDaysInMilliseconds)).Select(p => p.PlayerConfig).ToList();
    }

    #endregion
}
