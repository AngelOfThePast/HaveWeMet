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
    private readonly CurrentPlayerCache CurrentPlayers = new();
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
            var currentIds = this.CurrentPlayers.GetIds();

            this.YourCharacters = [];
            this.YourContentIds = LocalPlayerService.GetLocalPlayers().Select(c => c.ContentId)
                                                                      .ToHashSet();
            this.InitializeComparer();
            this.CurrentPlayers.ClearIds();
            this.PlayerCache.Initialize(this.Comparer);
            this.CurrentPlayers.Initialize(this.Comparer);
            this.PlayerCategoryCache.Initialize(this.Comparer);
            this.PlayerTagCache.Initialize(this.Comparer);

            this.CurrentPlayers.SaveIds();

            this.DbPlayers = RepositoryContext.PlayerRepository.GetAllPlayersWithRelations().ToList();
            EncounterTallyService.LoadAll(this.DbPlayers);
            this.DbCategoryRanks = ServiceContext.CategoryService.GetCategoryRanks();

            this.CurrentPlayers.SetIds(currentIds);
            foreach (var loadedPlayer in this.DbPlayers)
            {
                loadedPlayer.IsCurrent = currentIds.Contains(loadedPlayer.Id);
                this.PopulateDerivedFields(loadedPlayer);
                this.AddPlayerToCaches(loadedPlayer);
            }
        }
        finally
        {
            this.SetLock.ExitWriteLock();
            this.OnCacheUpdated?.Invoke();
        }
    }

    public void AddPlayer(Player player_to_add)
    {
        this.SetLock.EnterWriteLock();
        try
        {
            this.AddPlayerToCaches(player_to_add);
        }
        finally
        {
            this.SetLock.ExitWriteLock();
            this.OnCacheUpdated?.Invoke();
        }
    }

    public void RemovePlayer(int player_id_to_remove)
    {
        this.SetLock.EnterWriteLock();
        try
        {
            var playerToRemove = this.FindCachedPlayer(player_id_to_remove);
            if (playerToRemove != null)
            {
                this.RemovePlayerFromAllCaches(playerToRemove);
            }
        }
        finally
        {
            this.SetLock.ExitWriteLock();
            this.OnCacheUpdated?.Invoke();
        }
    }

    public void UpdatePlayer(Player player_to_update)
    {
        this.SetLock.EnterWriteLock();
        try
        {
            var existingPlayer = this.FindCachedPlayer(player_to_update.Id);
            if (existingPlayer != null)
            {
                player_to_update.EncounterTallies = existingPlayer.EncounterTallies;
                this.RemovePlayerFromAllCaches(existingPlayer);
                this.PopulateDerivedFields(player_to_update);
            }

            this.AddPlayerToCaches(player_to_update);
        }
        finally
        {
            this.SetLock.ExitWriteLock();
            this.OnCacheUpdated?.Invoke();
        }
    }

    public Player? GetPlayer(int player_id)
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.FindCachedPlayer(player_id);
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public Player? GetPlayer(ulong content_id)
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCache.FindFirst(p => p.ContentId == content_id) ?? this.YourCharacters.Values.FirstOrDefault(p => p.ContentId == content_id);
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public List<Player> GetPlayers(string player_name, uint world_id)
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCache.Get(p => p.Name == player_name &&
                                             p.WorldId == world_id);
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public Player? GetPlayer(uint entity_id)
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCache.FindFirst(p => p.EntityId == entity_id);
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
            return this.YourCharacters.Values.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                                             .ToList();
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public void MarkAsYourCharacter(ulong content_id)
    {
        this.SetLock.EnterWriteLock();
        try
        {
            this.YourContentIds.Add(content_id);
        }
        finally
        {
            this.SetLock.ExitWriteLock();
        }
    }

    private Player? FindCachedPlayer(int player_id)
    {
        return this.PlayerCache.Get(player_id) ?? this.YourCharacters.GetValueOrDefault(player_id);
    }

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
            return this.PlayerCache.GetAll().Where(filter)
                                            .ToList();
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public void AddCategory(int category_id_to_add)
    {
        this.SetLock.EnterWriteLock();
        try
        {
            this.PlayerCategoryCache.AddGroup(category_id_to_add);
        }
        finally
        {
            this.SetLock.ExitWriteLock();
        }
    }

    public void AddTag(int tag_id_to_add)
    {
        this.SetLock.EnterWriteLock();
        try
        {
            this.PlayerTagCache.AddGroup(tag_id_to_add);
        }
        finally
        {
            this.SetLock.ExitWriteLock();
        }
    }

    public void RemoveCategory(int category_id_to_remove)
    {
        var updatedPlayers = new List<Player>();
        this.SetLock.EnterWriteLock();
        try
        {
            var categoryCache = this.PlayerCategoryCache.GetGroup(category_id_to_remove);
            if (categoryCache != null)
            {
                updatedPlayers.AddRange(categoryCache.Values);
                foreach (var updatedPlayer in updatedPlayers)
                {
                    updatedPlayer.AssignedCategories.RemoveAll(c => c.Id == category_id_to_remove);
                    updatedPlayer.GroupLinks.RemoveAll(link => link.CategoryId == category_id_to_remove);
                    this.PopulateDerivedFields(updatedPlayer);
                }

                this.PlayerCategoryCache.RemoveGroup(category_id_to_remove);

                foreach (var updatedPlayer in updatedPlayers)
                {
                    this.RemovePlayerFromAllCaches(updatedPlayer);
                    this.AddPlayerToCaches(updatedPlayer);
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
            foreach (var cachedPlayer in this.PlayerCache.GetAll())
            {
                this.PopulateDerivedFields(cachedPlayer);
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
        MarkedPlayerLists.Invalidate();
        this.UsedMarkLists.Invalidate();
    }

    public List<PlayerListFilter> GetUsedMarkLists() => this.UsedMarkLists.Get();

    private List<PlayerListFilter> ReadUsedMarkLists()
    {
        return MarkedPlayerLists.Lists.Where(l => this.CountFilteredPlayers(MarkedPlayerLists.IsListedIn(l)) > 0)
                                      .ToList();
    }

    public List<Player> GetMarkedPlayers(PlayerListFilter list, uint marker_id, int start, int count, string search_text, SearchType search_type)
    {
        return this.GetFilteredPlayers(AndMatchesSearch(MarkedPlayerLists.IsListedIn(list, marker_id), search_text, search_type), start, count);
    }

    public int GetMarkedPlayersCount(PlayerListFilter list, uint marker_id, string search_text, SearchType search_type)
    {
        return this.CountFilteredPlayers(AndMatchesSearch(MarkedPlayerLists.IsListedIn(list, marker_id), search_text, search_type));
    }

    public List<Player> GetRecentPlayers(int start, int count, string search_text, SearchType search_type)
    {
        return this.GetPlayers(MatchesListSearch(search_text, search_type))
            .OrderByDescending(p => p.IsCurrent)
            .ThenByDescending(p => p.LastSeen)
            .Skip(start)
            .Take(count)
            .ToList();
    }

    public int GetRecentPlayersCount(string search_text, SearchType search_type)
    {
        return this.CountFilteredPlayers(MatchesListSearch(search_text, search_type));
    }

    public List<Player> GetMostSeenPlayers(int start, int count, string search_text, SearchType search_type)
    {
        return this.GetPlayers(MatchesListSearch(search_text, search_type))
            .OrderByDescending(TimesSeen.Meetings)
            .ThenByDescending(p => p.LastSeen)
            .Skip(start)
            .Take(count)
            .ToList();
    }

    public List<Player> GetContentPlayers(DutyCategory category, uint territory_id, int start, int count, string search_text, SearchType search_type)
    {
        return this.GetFilteredPlayers(AndMatchesSearch(this.IsInContent(category, territory_id), search_text, search_type), start, count);
    }

    public int GetContentPlayersCount(DutyCategory category, uint territory_id, string search_text, SearchType search_type)
    {
        return this.CountFilteredPlayers(AndMatchesSearch(this.IsInContent(category, territory_id), search_text, search_type));
    }

    public List<Player> GetSocialListPlayers(SocialListType list_type, int start, int count, string search_text, SearchType search_type)
    {
        return this.GetFilteredPlayers(AndMatchesSearch(this.IsInSocialList(list_type), search_text, search_type), start, count);
    }

    public int GetSocialListPlayersCount(SocialListType list_type, string search_text, SearchType search_type)
    {
        return this.CountFilteredPlayers(AndMatchesSearch(this.IsInSocialList(list_type), search_text, search_type));
    }

    public List<DutyCategory> GetContentCategories()
    {
        lock (this.ContentPlayerSetsLock)
        {
            this.RefreshContentPlayerSetsIfStale();
            return this.CategoryDuties.Keys.Order()
                                           .ToList();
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

    public List<SocialListType> GetSocialListTypes()
    {
        return this.SocialListContentIds.Get().Keys.Order()
                                                   .ToList();
    }

    private static Func<Player, bool> MatchesListSearch(string search_text, SearchType search_type)
    {
        var matchesSearch = PlayerSearchService.GetSearchFilter(search_text, search_type);
        var isKept = SeenMinimum.Keeps();
        return player => matchesSearch(player) &&
                         isKept(player);
    }

    public Dictionary<int, Dictionary<DutyCategory, int>> GetPlayerContentCounts()
    {
        lock (this.ContentPlayerSetsLock)
        {
            this.RefreshContentPlayerSetsIfStale();
            return this.PlayerContentCounts;
        }
    }

    private static Func<Player, bool> AndMatchesSearch(Func<Player, bool> filter, string search_text, SearchType search_type)
    {
        var matchesSearch = MatchesListSearch(search_text, search_type);
        return player => filter(player) &&
                         matchesSearch(player);
    }

    private Func<Player, bool> IsInContent(DutyCategory category, uint territory_id)
    {
        var playerIds = this.ContentPlayerIds(category, territory_id);
        return player => playerIds.Contains(player.Id);
    }

    private HashSet<int> ContentPlayerIds(DutyCategory category, uint territory_id)
    {
        lock (this.ContentPlayerSetsLock)
        {
            this.RefreshContentPlayerSetsIfStale();
            var playerIds = territory_id == 0 ? this.CategoryPlayerIds.GetValueOrDefault(category) : this.TerritoryPlayerIds.GetValueOrDefault(territory_id);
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
        foreach (var dutyVisits in territoryRows)
        {
            var territoryId = (uint)dutyVisits.territory_type_id;
            if (!territoryPlayerIds.TryGetValue(territoryId, out var playerIds))
            {
                territoryPlayerIds[territoryId] = playerIds = [];
            }

            playerIds.Add(dutyVisits.player_id);
        }

        var dutiesByCategory = territoryPlayerIds.Keys
            .GroupBy(DutyCategories.Of)
            .Where(g => g.Key != DutyCategory.Other)
            .ToList();
        this.TerritoryPlayerIds = territoryPlayerIds;
        this.CategoryDuties = dutiesByCategory.ToDictionary(g => g.Key, g => g.OrderBy(DutyCategories.FinderOrder)
                                                                              .ToList());
        this.CategoryPlayerIds = dutiesByCategory.ToDictionary(g => g.Key, g => g.SelectMany(t => territoryPlayerIds[t])
                                                                                 .ToHashSet());
        this.PlayerContentCounts = ReadPlayerContentCounts(territoryRows);
        this.ContentPlayerSetsUpdated = Environment.TickCount64;
    }

    private static Dictionary<int, Dictionary<DutyCategory, int>> ReadPlayerContentCounts(List<PlayerTerritoryDTO> territory_rows)
    {
        var playerCounts = new Dictionary<int, Dictionary<DutyCategory, int>>();
        foreach (var dutyVisits in territory_rows)
        {
            var category = DutyCategories.Of((uint)dutyVisits.territory_type_id);
            if (category != DutyCategory.Other)
            {
                AddPlayerCount(playerCounts, dutyVisits.player_id, category, (int)dutyVisits.encounter_count);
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

    private static void AddPlayerCount(Dictionary<int, Dictionary<DutyCategory, int>> player_counts, int player_id, DutyCategory category, int count)
    {
        if (!player_counts.TryGetValue(player_id, out var counts))
        {
            player_counts[player_id] = counts = [];
        }

        counts[category] = counts.GetValueOrDefault(category) + count;
    }

    private Func<Player, bool> IsInSocialList(SocialListType list_type)
    {
        var lists = this.SocialListContentIds.Get();
        var contentIds = list_type == SocialListType.None
            ? lists.Values.SelectMany(i => i)
                          .ToHashSet()
            : lists.GetValueOrDefault(list_type) ?? [];
        return player => contentIds.Contains(player.ContentId);
    }

    public List<Player> GetPartyPlayers(int start, int count)
    {
        return this.GetFilteredPlayers(IsInParty(), start, count);
    }

    public List<Player> GetPartyPlayers(int start, int count, string search_text, SearchType search_type)
    {
        return this.GetFilteredPlayers(IsInPartyAndMatchesSearch(search_text, search_type), start, count);
    }

    public int GetPartyPlayersCount()
    {
        return this.CountFilteredPlayers(IsInParty());
    }

    public int GetPartyPlayersCount(string search_text, SearchType search_type)
    {
        return this.CountFilteredPlayers(IsInPartyAndMatchesSearch(search_text, search_type));
    }

    public List<Player> GetViewedListingPlayers(int start, int count)
    {
        return this.GetFilteredPlayers(IsInViewedListing(), start, count);
    }

    public List<Player> GetViewedListingPlayers(int start, int count, string search_text, SearchType search_type)
    {
        return this.GetFilteredPlayers(IsInViewedListingAndMatchesSearch(search_text, search_type), start, count);
    }

    public int GetViewedListingPlayersCount()
    {
        return this.CountFilteredPlayers(IsInViewedListing());
    }

    public int GetViewedListingPlayersCount(string search_text, SearchType search_type)
    {
        return this.CountFilteredPlayers(IsInViewedListingAndMatchesSearch(search_text, search_type));
    }

    private static Func<Player, bool> IsInViewedListing()
    {
        var listingContentIds = Plugin.PartyFinderWatcher.ReadViewedListingContentIds();
        return player => listingContentIds.Contains(player.ContentId);
    }

    private static Func<Player, bool> IsInViewedListingAndMatchesSearch(string search_text, SearchType search_type)
    {
        var isInListing = IsInViewedListing();
        var matchesSearch = PlayerSearchService.GetSearchFilter(search_text, search_type);
        return player => isInListing(player) &&
                         matchesSearch(player);
    }

    private static Func<Player, bool> IsInParty()
    {
        var partyContentIds = PartyRoster.ReadCurrentContentIds();
        return player => partyContentIds.Contains(player.ContentId);
    }

    private static Func<Player, bool> IsInPartyAndMatchesSearch(string search_text, SearchType search_type)
    {
        var isInParty = IsInParty();
        var matchesSearch = PlayerSearchService.GetSearchFilter(search_text, search_type);
        return player => isInParty(player) &&
                         matchesSearch(player);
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

    public List<Player> GetAllPlayers(int start, int count, string search_text, SearchType search_type)
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCache.Get(MatchesListSearch(search_text, search_type), start, count);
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

    public int GetAllPlayersCount(string search_text, SearchType search_type)
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCache.Count(MatchesListSearch(search_text, search_type));
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public void ReplaceOpenPlayerEncounters(IReadOnlyDictionary<int, int> replaced_ids)
    {
        foreach (var currentPlayer in this.GetCurrentPlayers())
        {
            if (replaced_ids.TryGetValue(currentPlayer.OpenPlayerEncounterId, out var keptId))
            {
                currentPlayer.OpenPlayerEncounterId = keptId;
            }
        }
    }

    public List<Player> GetCurrentPlayers()
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.CurrentPlayers.GetAll();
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
            return this.CurrentPlayers.Get(start, count);
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public List<Player> GetCurrentPlayers(int start, int count, string search_text, SearchType search_type)
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.CurrentPlayers.Get(MatchesListSearch(search_text, search_type), start, count);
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
            return this.CurrentPlayers.Count();
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public int GetCurrentPlayersCount(string search_text, SearchType search_type)
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.CurrentPlayers.Count(MatchesListSearch(search_text, search_type));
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
            .OrderBy(p => ranks.GetValueOrDefault(p.PrimaryCategoryId, int.MaxValue))
            .Skip(start)
            .Take(count)
            .ToList();
    }

    public List<Player> GetCategoryPlayers(int category_id)
    {
        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCategoryCache.GetGroup(category_id)?.Values.ToList() ?? new List<Player>();
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public List<Player> GetCategoryPlayers(int category_id, int start, int count)
    {
        if (category_id == AllFilterId)
        {
            return this.GetPlayersByGroupOrder(MarkedPlayerLists.HasAnyGroup, start, count);
        }

        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCategoryCache.Get(category_id, start, count);
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public List<Player> GetCategoryPlayers(int category_id, int start, int count, string search_text, SearchType search_type)
    {
        if (category_id == AllFilterId)
        {
            return this.GetPlayersByGroupOrder(AndMatchesSearch(MarkedPlayerLists.HasAnyGroup, search_text, search_type), start, count);
        }

        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCategoryCache.Get(category_id, MatchesListSearch(search_text, search_type), start, count);
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public int GetCategoryPlayersCount(int category_id)
    {
        if (category_id == AllFilterId)
        {
            return this.CountFilteredPlayers(MarkedPlayerLists.HasAnyGroup);
        }

        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCategoryCache.Count(category_id);
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public int GetCategoryPlayersCount(int category_id, string search_text, SearchType search_type)
    {
        if (category_id == AllFilterId)
        {
            return this.CountFilteredPlayers(AndMatchesSearch(MarkedPlayerLists.HasAnyGroup, search_text, search_type));
        }

        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerCategoryCache.Count(category_id, MatchesListSearch(search_text, search_type));
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public List<Player> GetTagPlayers(int tag_id, int start, int count)
    {
        if (tag_id == AllFilterId)
        {
            return this.GetFilteredPlayers(MarkedPlayerLists.HasYourTag, start, count);
        }

        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerTagCache.Get(tag_id, start, count);
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public List<Player> GetTagPlayers(int tag_id, int start, int count, string search_text, SearchType search_type)
    {
        if (tag_id == AllFilterId)
        {
            return this.GetFilteredPlayers(AndMatchesSearch(MarkedPlayerLists.HasYourTag, search_text, search_type), start, count);
        }

        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerTagCache.Get(tag_id, MatchesListSearch(search_text, search_type), start, count);
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public int GetTagPlayersCount(int tag_id)
    {
        if (tag_id == AllFilterId)
        {
            return this.CountFilteredPlayers(MarkedPlayerLists.HasYourTag);
        }

        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerTagCache.Count(tag_id);
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    public int GetTagPlayersCount(int tag_id, string search_text, SearchType search_type)
    {
        if (tag_id == AllFilterId)
        {
            return this.CountFilteredPlayers(AndMatchesSearch(MarkedPlayerLists.HasYourTag, search_text, search_type));
        }

        this.SetLock.EnterReadLock();
        try
        {
            return this.PlayerTagCache.Count(tag_id, MatchesListSearch(search_text, search_type));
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

    public int GetPlayersForDeletionCount(IReadOnlyCollection<int> group_ids)
    {
        return this.GetPlayersForDeletion(group_ids).Count;
    }

    public int GetPlayerConfigsForDeletionCount(IReadOnlyCollection<int> group_ids)
    {
        return this.GetPlayerConfigsForDeletion(group_ids).Count;
    }

    public void PopulateDerivedFields(Player player)
    {
        PlayerCategoryService.SetPrimaryCategoryId(player, this.DbCategoryRanks);
        var colorId = PlayerConfigService.GetNameColor(player);
        var color = Sheets.TextColorLookup.TryGetValue(colorId, out var uiColor) ? uiColor : new TextColor();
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

    private void RemovePlayerFromAllCaches(Player player_to_remove)
    {
        this.YourCharacters.Remove(player_to_remove.Id);
        this.PlayerCache.Remove(player_to_remove);
        this.CurrentPlayers.Remove(player_to_remove);
        this.PlayerCategoryCache.Remove(player_to_remove);
        this.PlayerTagCache.Remove(player_to_remove);
    }

    private void InitializeComparer()
    {
        this.Comparer = new PlayerComparer(ServiceContext.ConfigService.GetConfig().PlayerSortOrder);
    }

    private void AddPlayerToCaches(Player player_to_add)
    {
        player_to_add.IsYourCharacter = this.YourContentIds.Contains(player_to_add.ContentId);
        if (player_to_add.IsYourCharacter)
        {
            this.YourCharacters[player_to_add.Id] = player_to_add;
            return;
        }

        this.PlayerCache.Add(player_to_add);
        this.CurrentPlayers.Add(player_to_add);
        this.PlayerCategoryCache.Add(player_to_add);
        this.PlayerTagCache.Add(player_to_add);
    }

    private static bool IsInAnyGroup(Player player, IReadOnlyCollection<int> group_ids)
    {
        return group_ids.Count == 0 ||
               player.AssignedCategories.Any(c => group_ids.Contains(c.Id));
    }

    public List<Player> GetPlayersForDeletion(IReadOnlyCollection<int> group_ids)
    {
        var playersWithEncounters = RepositoryContext.PlayerEncounterRepository.GetPlayersWithEncounters();
        var currentTimeUnix = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var options = ServiceContext.ConfigService.GetConfig().PlayerDataActionOptions;
        var filterByGroup = group_ids.Count > 0;
        return this.PlayerCache.Get(p =>
            IsInAnyGroup(p, group_ids) &&
            (!options.KeepPlayersWithNotes ||
             string.IsNullOrEmpty(p.Notes)) &&
            (filterByGroup ||
             !options.KeepPlayersWithCategories ||
             p.AssignedCategories.Count == 0) &&
            (!options.KeepPlayersWithAnySettings ||
             p.PlayerConfig.Id == 0) &&
            (!options.KeepPlayersWithEncounters ||
             !playersWithEncounters.Contains(p.Id)) &&
            (!options.KeepPlayersSeenInLast90Days ||
             currentTimeUnix - p.LastSeen > NinetyDaysInMilliseconds));
    }

    public List<PlayerConfig> GetPlayerConfigsForDeletion(IReadOnlyCollection<int> group_ids)
    {
        var playersWithEncounters = RepositoryContext.PlayerEncounterRepository.GetPlayersWithEncounters();
        var currentTimeUnix = DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
        var options = ServiceContext.ConfigService.GetConfig().PlayerSettingsDataActionOptions;
        var filterByGroup = group_ids.Count > 0;
        return this.PlayerCache.Get(p =>
            p.PlayerConfig.Id != 0 &&
            IsInAnyGroup(p, group_ids) &&
            (!options.KeepSettingsForPlayersWithNotes ||
             string.IsNullOrEmpty(p.Notes)) &&
            (filterByGroup ||
             !options.KeepSettingsForPlayersWithCategories ||
             p.AssignedCategories.Count == 0) &&
            (!options.KeepSettingsForPlayersWithEncounters ||
             !playersWithEncounters.Contains(p.Id)) &&
            (!options.KeepSettingsForPlayersSeenInLast90Days ||
             currentTimeUnix - p.LastSeen > NinetyDaysInMilliseconds)).Select(p => p.PlayerConfig)
                                                                      .ToList();
    }

    #endregion
}
