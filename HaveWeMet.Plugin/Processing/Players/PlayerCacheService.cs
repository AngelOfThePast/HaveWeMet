using System;
using System.Collections.Generic;
using System.Diagnostics.CodeAnalysis;
using System.Linq;
using System.Threading;

namespace HaveWeMet;

public class PlayerCacheService
{
    #region Fields

    public const int AllFilterId = 0;
    private const long NinetyDaysInMilliseconds = 7776000000;
    private const long PlayerSetsLifetimeMs = 30000;

    #endregion

    #region Properties

    private ReaderWriterLockSlim SetLock { get; } = new(LockRecursionPolicy.NoRecursion);
    private IComparer<Player> Comparer { get; set; }
    private PlayerCache AllPlayers { get; set; }
    private PlayerCache CurrentPlayers { get; set; }
    private GroupedPlayerCache PlayersByGroup { get; set; }
    private GroupedPlayerCache PlayersByTag { get; set; }
    private Dictionary<int, Player> YourCharacters { get; set; } = [];
    private HashSet<ulong> YourContentIds { get; set; } = [];
    private Dictionary<int, int> GroupRanks { get; set; } = [];
    private Lock ContentPlayerSetsLock { get; } = new();
    private Dictionary<uint, HashSet<int>> TerritoryPlayerIds { get; set; } = [];
    private Dictionary<DutyCategory, HashSet<int>> CategoryPlayerIds { get; set; } = [];
    private Dictionary<DutyCategory, List<uint>> CategoryDuties { get; set; } = [];
    private Dictionary<int, Dictionary<DutyCategory, int>> PlayerContentCounts { get; set; } = [];
    private long ContentPlayerSetsUpdated { get; set; }
    private ExpiringValue<Dictionary<SocialListType, HashSet<ulong>>> SocialListContentIds { get; } = new(SocialListService.ReadSocialListContentIds, PlayerSetsLifetimeMs);
    private ExpiringValue<List<PlayerListFilter>> UsedMarkLists { get; }

    #endregion

    #region Events

    public event Action? CacheUpdated;

    #endregion

    #region Constructors

    public PlayerCacheService()
    {
        this.UsedMarkLists = new ExpiringValue<List<PlayerListFilter>>(this.ReadUsedMarkLists, PlayerSetsLifetimeMs);
        this.ClearCaches();
    }

    #endregion

    #region Loading

    public void LoadPlayers()
    {
        PinnedRuns.Forget();
        RunGroups.Forget();
        this.Change(() =>
        {
            var openEncounterIds = this.CurrentPlayers.GetAll().ToDictionary(p => p.Id, p => p.OpenPlayerEncounterId);
            var loadedPlayers = RepositoryContext.PlayerRepository.GetAllPlayersWithRelations().ToList();
            EncounterTallyService.LoadAll(loadedPlayers);
            this.ClearCaches();
            this.YourCharacters = [];
            this.YourContentIds = LocalPlayerService.GetLocalPlayers().Select(c => c.ContentId)
                                                                      .ToHashSet();
            this.GroupRanks = ServiceContext.GroupService.GetGroupRanks();
            foreach (var loadedPlayer in loadedPlayers)
            {
                loadedPlayer.IsCurrent = openEncounterIds.ContainsKey(loadedPlayer.Id);
                loadedPlayer.OpenPlayerEncounterId = openEncounterIds.GetValueOrDefault(loadedPlayer.Id);
                this.PopulateDerivedFields(loadedPlayer);
                this.AddToCaches(loadedPlayer);
            }
        });
    }

    [MemberNotNull(nameof(Comparer), nameof(AllPlayers), nameof(CurrentPlayers), nameof(PlayersByGroup), nameof(PlayersByTag))]
    private void ClearCaches()
    {
        this.Comparer = CreateComparer();
        this.AllPlayers = new PlayerCache(this.Comparer);
        this.CurrentPlayers = new PlayerCache(this.Comparer);
        this.PlayersByGroup = new GroupedPlayerCache(this.Comparer);
        this.PlayersByTag = new GroupedPlayerCache(this.Comparer);
    }

    #endregion

    #region Get

    public Player? GetPlayer(int player_id)
    {
        return this.Read(() => this.FindCachedPlayer(player_id));
    }

    public Player? GetPlayer(ulong content_id)
    {
        return content_id == 0 ? null : this.Read(() => this.AllPlayers.FindFirst(p => p.ContentId == content_id) ?? this.YourCharacters.Values.FirstOrDefault(p => p.ContentId == content_id));
    }

    public Player? GetPlayer(uint entity_id)
    {
        return this.Read(() => this.AllPlayers.FindFirst(p => p.EntityId == entity_id));
    }

    public List<Player> GetCurrentPlayers()
    {
        return this.Read(() => this.CurrentPlayers.GetAll());
    }

    public List<Player> GetYourCharacters()
    {
        return this.Read(() => this.YourCharacters.Values.OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                                                         .ToList());
    }

    public List<Player> GetAllPlayers(int start, int count, string search_text, SearchType search_type)
    {
        return this.GetPlayers(MatchesListSearch(search_text, search_type), start, count);
    }

    public int GetAllPlayersCount()
    {
        return this.Read(() => this.AllPlayers.Count());
    }

    public int GetAllPlayersCount(string search_text, SearchType search_type) => this.CountPlayers(MatchesListSearch(search_text, search_type));

    public List<Player> GetRecentPlayers(int start, int count, string search_text, SearchType search_type)
    {
        return this.GetPlayers(MatchesListSearch(search_text, search_type)).OrderByDescending(p => p.IsCurrent)
                                                                           .ThenByDescending(p => p.LastSeen)
                                                                           .Skip(start)
                                                                           .Take(count)
                                                                           .ToList();
    }

    public int GetRecentPlayersCount(string search_text, SearchType search_type) => this.CountPlayers(MatchesListSearch(search_text, search_type));

    public List<Player> GetMostSeenPlayers(int start, int count, string search_text, SearchType search_type)
    {
        return this.GetPlayers(MatchesListSearch(search_text, search_type)).OrderByDescending(TimesSeen.Meetings)
                                                                           .ThenByDescending(p => p.LastSeen)
                                                                           .Skip(start)
                                                                           .Take(count)
                                                                           .ToList();
    }

    public List<Player> GetPartyPlayers(int start, int count, string search_text, SearchType search_type)
    {
        return this.GetPlayers(IsInParty(search_text, search_type), start, count);
    }

    public int GetPartyPlayersCount(string search_text, SearchType search_type) => this.CountPlayers(IsInParty(search_text, search_type));

    private static Func<Player, bool> IsInParty(string search_text, SearchType search_type)
    {
        return IsOneOf(PartyRoster.ReadCurrentContentIds(), PlayerSearchService.GetSearchFilter(search_text, search_type));
    }

    public List<Player> GetViewedListingPlayers(int start, int count, string search_text, SearchType search_type)
    {
        return this.GetPlayers(IsInViewedListing(search_text, search_type), start, count);
    }

    public int GetViewedListingPlayersCount(string search_text, SearchType search_type) => this.CountPlayers(IsInViewedListing(search_text, search_type));

    private static Func<Player, bool> IsInViewedListing(string search_text, SearchType search_type)
    {
        return IsOneOf(Plugin.PartyFinderWatcher.ReadViewedListingContentIds(), PlayerSearchService.GetSearchFilter(search_text, search_type));
    }

    private static Func<Player, bool> IsOneOf(HashSet<ulong> content_ids, Func<Player, bool> matches_search)
    {
        return player => content_ids.Contains(player.ContentId) && matches_search(player);
    }

    public List<Player> GetGroupPlayers(int group_id)
    {
        return this.Read(() => this.PlayersByGroup.GetAll(group_id));
    }

    public List<Player> GetGroupPlayers(int group_id, int start, int count, string search_text, SearchType search_type)
    {
        if (group_id != AllFilterId)
        {
            var matchesSearch = MatchesListSearch(search_text, search_type);
            return this.Read(() => this.PlayersByGroup.Get(group_id, matchesSearch, start, count));
        }

        var ranks = ServiceContext.GroupService.GetGroupRanks();
        return this.GetPlayers(AndMatchesSearch(MarkedPlayerLists.HasAnyGroup, search_text, search_type)).OrderBy(p => ranks.GetValueOrDefault(p.PrimaryGroupId, int.MaxValue))
                                                                                                         .Skip(start)
                                                                                                         .Take(count)
                                                                                                         .ToList();
    }

    public int GetGroupPlayersCount(int group_id, string search_text, SearchType search_type)
    {
        if (group_id == AllFilterId)
        {
            return this.CountPlayers(AndMatchesSearch(MarkedPlayerLists.HasAnyGroup, search_text, search_type));
        }

        var matchesSearch = MatchesListSearch(search_text, search_type);
        return this.Read(() => this.PlayersByGroup.Count(group_id, matchesSearch));
    }

    public List<Player> GetTagPlayers(int tag_id, int start, int count, string search_text, SearchType search_type)
    {
        if (tag_id == AllFilterId)
        {
            return this.GetPlayers(AndMatchesSearch(MarkedPlayerLists.HasYourTag, search_text, search_type), start, count);
        }

        var matchesSearch = MatchesListSearch(search_text, search_type);
        return this.Read(() => this.PlayersByTag.Get(tag_id, matchesSearch, start, count));
    }

    public int GetTagPlayersCount(int tag_id)
    {
        return this.Read(() => this.PlayersByTag.Count(tag_id));
    }

    public int GetTagPlayersCount(int tag_id, string search_text, SearchType search_type)
    {
        if (tag_id == AllFilterId)
        {
            return this.CountPlayers(AndMatchesSearch(MarkedPlayerLists.HasYourTag, search_text, search_type));
        }

        var matchesSearch = MatchesListSearch(search_text, search_type);
        return this.Read(() => this.PlayersByTag.Count(tag_id, matchesSearch));
    }

    public List<PlayerListFilter> GetUsedMarkLists() => this.UsedMarkLists.Get();

    private List<PlayerListFilter> ReadUsedMarkLists()
    {
        return MarkedPlayerLists.Lists.Where(l => this.CountPlayers(MarkedPlayerLists.IsListedIn(l)) > 0)
                                      .ToList();
    }

    public List<Player> GetMarkedPlayers(PlayerListFilter list, uint marker_id, int start, int count, string search_text, SearchType search_type)
    {
        return this.GetPlayers(AndMatchesSearch(MarkedPlayerLists.IsListedIn(list, marker_id), search_text, search_type), start, count);
    }

    public int GetMarkedPlayersCount(PlayerListFilter list, uint marker_id, string search_text, SearchType search_type)
    {
        return this.CountPlayers(AndMatchesSearch(MarkedPlayerLists.IsListedIn(list, marker_id), search_text, search_type));
    }

    public List<Player> GetSocialListPlayers(SocialListType list_type, int start, int count, string search_text, SearchType search_type)
    {
        return this.GetPlayers(AndMatchesSearch(this.IsInSocialList(list_type), search_text, search_type), start, count);
    }

    public int GetSocialListPlayersCount(SocialListType list_type, string search_text, SearchType search_type)
    {
        return this.CountPlayers(AndMatchesSearch(this.IsInSocialList(list_type), search_text, search_type));
    }

    private Func<Player, bool> IsInSocialList(SocialListType list_type)
    {
        var contentIds = this.SocialListContentIds.Get().Where(l => list_type == SocialListType.None || l.Key == list_type)
                                                            .SelectMany(l => l.Value)
                                                            .ToHashSet();
        return player => contentIds.Contains(player.ContentId);
    }

    public List<SocialListType> GetSocialListTypes()
    {
        return this.SocialListContentIds.Get().Keys.Order()
                                                   .ToList();
    }

    public List<Player> GetContentPlayers(DutyCategory category, uint territory_id, int start, int count, string search_text, SearchType search_type)
    {
        return this.GetPlayers(AndMatchesSearch(this.IsInContent(category, territory_id), search_text, search_type), start, count);
    }

    public int GetContentPlayersCount(DutyCategory category, uint territory_id, string search_text, SearchType search_type)
    {
        return this.CountPlayers(AndMatchesSearch(this.IsInContent(category, territory_id), search_text, search_type));
    }

    private static Func<Player, bool> AndMatchesSearch(Func<Player, bool> filter, string search_text, SearchType search_type)
    {
        var matchesSearch = MatchesListSearch(search_text, search_type);
        return player => filter(player) && matchesSearch(player);
    }

    private static Func<Player, bool> MatchesListSearch(string search_text, SearchType search_type)
    {
        var matchesSearch = PlayerSearchService.GetSearchFilter(search_text, search_type);
        var isKept = SeenMinimum.Keeps();
        return player => matchesSearch(player) && isKept(player);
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

    public Dictionary<int, Dictionary<DutyCategory, int>> GetPlayerContentCounts()
    {
        lock (this.ContentPlayerSetsLock)
        {
            this.RefreshContentPlayerSetsIfStale();
            return this.PlayerContentCounts;
        }
    }

    private void RefreshContentPlayerSetsIfStale()
    {
        if (this.ContentPlayerSetsUpdated != 0 && Environment.TickCount64 - this.ContentPlayerSetsUpdated < PlayerSetsLifetimeMs)
        {
            return;
        }

        var playerTerritories = PlayerEncounterService.GetPlayerTerritories().ToList();
        this.TerritoryPlayerIds = playerTerritories.GroupBy(v => (uint)v.territory_type_id, v => v.player_id)
                                                   .ToDictionary(g => g.Key, g => g.ToHashSet());
        var dutiesByCategory = this.TerritoryPlayerIds.Keys.GroupBy(DutyCategories.Of)
                                                           .Where(g => g.Key != DutyCategory.Other)
                                                           .ToList();
        this.CategoryDuties = dutiesByCategory.ToDictionary(g => g.Key, g => g.OrderBy(DutyCategories.FinderOrder).ToList());
        this.CategoryPlayerIds = dutiesByCategory.ToDictionary(g => g.Key, g => g.SelectMany(t => this.TerritoryPlayerIds[t]).ToHashSet());
        this.PlayerContentCounts = ReadPlayerContentCounts(playerTerritories);
        this.ContentPlayerSetsUpdated = Environment.TickCount64;
    }

    private static Dictionary<int, Dictionary<DutyCategory, int>> ReadPlayerContentCounts(List<PlayerTerritoryDTO> player_territories)
    {
        var playerCounts = new Dictionary<int, Dictionary<DutyCategory, int>>();
        foreach (var visits in player_territories)
        {
            AddPlayerCount(playerCounts, visits.player_id, DutyCategories.Of((uint)visits.territory_type_id), (int)visits.encounter_count);
        }

        foreach (var repeat in RunGroups.AllRepeats)
        {
            AddPlayerCount(playerCounts, repeat.PlayerId, DutyCategories.Of(repeat.TerritoryId), -repeat.Count);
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
        if (category == DutyCategory.Other)
        {
            return;
        }

        if (!player_counts.TryGetValue(player_id, out var counts))
        {
            player_counts[player_id] = counts = [];
        }

        counts[category] = counts.GetValueOrDefault(category) + count;
    }

    public int GetPlayerConfigCount()
    {
        return this.CountPlayers(p => p.PlayerConfig.Id != 0);
    }

    private int CountPlayers(Func<Player, bool> filter)
    {
        return this.Read(() => this.AllPlayers.Count(filter));
    }

    public int GetPlayersForDeletionCount(IReadOnlyCollection<int> group_ids) => this.GetPlayersForDeletion(group_ids).Count;

    public List<Player> GetPlayersForDeletion(IReadOnlyCollection<int> group_ids)
    {
        var options = ServiceContext.ConfigService.GetConfig().PlayerDataActionOptions;
        var keptIds = options.KeepPlayersWithEncounters ? RepositoryContext.PlayerEncounterRepository.GetPlayersWithEncounters() : [];
        var keepsGrouped = options.KeepPlayersWithCategories && group_ids.Count == 0;
        return this.GetPlayers(p => IsInAnyGroup(p, group_ids) &&
                                    !keptIds.Contains(p.Id) &&
                                    !(keepsGrouped &&
                                      p.AssignedGroups.Count > 0) &&
                                    !(options.KeepPlayersWithNotes &&
                                      !string.IsNullOrEmpty(p.Notes)) &&
                                    !(options.KeepPlayersWithAnySettings &&
                                      p.PlayerConfig.Id != 0) &&
                                    !(options.KeepPlayersSeenInLast90Days &&
                                      IsSeenLately(p)));
    }

    public int GetPlayerConfigsForDeletionCount(IReadOnlyCollection<int> group_ids) => this.GetPlayerConfigsForDeletion(group_ids).Count;

    public List<PlayerConfig> GetPlayerConfigsForDeletion(IReadOnlyCollection<int> group_ids)
    {
        var options = ServiceContext.ConfigService.GetConfig().PlayerSettingsDataActionOptions;
        var keptIds = options.KeepSettingsForPlayersWithEncounters ? RepositoryContext.PlayerEncounterRepository.GetPlayersWithEncounters() : [];
        var keepsGrouped = options.KeepSettingsForPlayersWithCategories && group_ids.Count == 0;
        var players = this.GetPlayers(p => p.PlayerConfig.Id != 0 &&
                                           IsInAnyGroup(p, group_ids) &&
                                           !keptIds.Contains(p.Id) &&
                                           !(keepsGrouped &&
                                             p.AssignedGroups.Count > 0) &&
                                           !(options.KeepSettingsForPlayersWithNotes &&
                                             !string.IsNullOrEmpty(p.Notes)) &&
                                           !(options.KeepSettingsForPlayersSeenInLast90Days &&
                                             IsSeenLately(p)));
        return players.Select(p => p.PlayerConfig)
                      .ToList();
    }

    private static bool IsInAnyGroup(Player player, IReadOnlyCollection<int> group_ids)
    {
        return group_ids.Count == 0 || player.AssignedGroups.Any(g => group_ids.Contains(g.Id));
    }

    private static bool IsSeenLately(Player player)
    {
        return Clock.Now - player.LastSeen <= NinetyDaysInMilliseconds;
    }

    public List<Player> GetPlayers()
    {
        return this.Read(() => this.AllPlayers.GetAll());
    }

    public List<Player> GetPlayers(string player_name, uint world_id)
    {
        return this.GetPlayers(p => p.Name == player_name && p.WorldId == world_id);
    }

    public List<Player> GetPlayers(Func<Player, bool> filter)
    {
        return this.Read(() => this.AllPlayers.Get(filter));
    }

    private List<Player> GetPlayers(Func<Player, bool> filter, int start, int count)
    {
        return this.Read(() => this.AllPlayers.Get(filter, start, count));
    }

    private T Read<T>(Func<T> read)
    {
        this.SetLock.EnterReadLock();
        try
        {
            return read();
        }
        finally
        {
            this.SetLock.ExitReadLock();
        }
    }

    #endregion

    #region Add

    public void AddPlayer(Player player_to_add)
    {
        this.Change(() => this.AddToCaches(player_to_add));
    }

    public void MarkAsYourCharacter(ulong content_id)
    {
        this.Write(() => this.YourContentIds.Add(content_id));
    }

    #endregion

    #region Update

    public void UpdatePlayer(Player player_to_update)
    {
        this.Change(() =>
        {
            var existingPlayer = this.FindCachedPlayer(player_to_update.Id);
            if (existingPlayer != null)
            {
                player_to_update.EncounterTallies = existingPlayer.EncounterTallies;
                this.RemoveFromCaches(existingPlayer);
                this.PopulateDerivedFields(player_to_update);
                this.AddToCaches(player_to_update);
            }
        });
    }

    public void ReplaceOpenPlayerEncounters(IReadOnlyDictionary<int, int> replaced_ids)
    {
        foreach (var currentPlayer in this.GetCurrentPlayers().Where(p => replaced_ids.ContainsKey(p.OpenPlayerEncounterId)))
        {
            currentPlayer.OpenPlayerEncounterId = replaced_ids[currentPlayer.OpenPlayerEncounterId];
        }
    }

    public void InvalidatePlayerGroups()
    {
        this.ContentPlayerSetsUpdated = 0;
        this.SocialListContentIds.Invalidate();
        MarkedPlayerLists.Invalidate();
        this.UsedMarkLists.Invalidate();
    }

    public void Resort()
    {
        this.Change(() =>
        {
            this.GroupRanks = ServiceContext.GroupService.GetGroupRanks();
            foreach (var cachedPlayer in this.AllPlayers.GetAll())
            {
                this.PopulateDerivedFields(cachedPlayer);
            }

            this.ResortShownCache();
        });
    }

    private void ResortShownCache()
    {
        this.Comparer = CreateComparer();
        this.AllPlayers.Resort(this.Comparer);
        switch (ServiceContext.ConfigService.GetConfig().PlayerListFilter)
        {
            case PlayerListFilter.PlayersByGroup:
                this.PlayersByGroup.Resort(this.Comparer);
                break;
            case PlayerListFilter.PlayersByTag:
                this.PlayersByTag.Resort(this.Comparer);
                break;
        }
    }

    public void PopulateDerivedFields(Player player)
    {
        PlayerGroupService.SetPrimaryGroupId(player, this.GroupRanks);
        var color = Sheets.TextColorLookup.GetValueOrDefault(PlayerConfigService.GetNameColor(player)) ?? new TextColor();
        player.PlayerListNameColor = Sheets.ToColor(color.Foreground);
        player.ListIcons = ListIconResolver.Resolve(player);
    }

    #endregion

    #region Delete

    public void RemovePlayer(int player_id)
    {
        this.Change(() =>
        {
            var playerToRemove = this.FindCachedPlayer(player_id);
            if (playerToRemove != null)
            {
                this.RemoveFromCaches(playerToRemove);
            }
        });
    }

    public void RemoveGroup(int group_id)
    {
        this.Change(() =>
        {
            foreach (var groupPlayer in this.PlayersByGroup.GetAll(group_id))
            {
                this.RemoveFromCaches(groupPlayer);
                groupPlayer.AssignedGroups = groupPlayer.AssignedGroups.Where(g => g.Id != group_id)
                                                                       .ToList();
                groupPlayer.GroupLinks = groupPlayer.GroupLinks.Where(l => l.GroupId != group_id)
                                                               .ToList();
                this.PopulateDerivedFields(groupPlayer);
                this.AddToCaches(groupPlayer);
            }

            this.PlayersByGroup.RemoveGroup(group_id);
            this.ResortShownCache();
        });
    }

    #endregion

    #region Helpers

    private void Change(Action change)
    {
        try
        {
            this.Write(change);
        }
        finally
        {
            this.CacheUpdated?.Invoke();
        }
    }

    private void Write(Action write)
    {
        this.SetLock.EnterWriteLock();
        try
        {
            write();
        }
        finally
        {
            this.SetLock.ExitWriteLock();
        }
    }

    private static PlayerComparer CreateComparer() => new(ServiceContext.ConfigService.GetConfig().PlayerSortOrder);

    private Player? FindCachedPlayer(int player_id) => this.AllPlayers.Get(player_id) ?? this.YourCharacters.GetValueOrDefault(player_id);

    private void AddToCaches(Player player_to_add)
    {
        player_to_add.IsYourCharacter = this.YourContentIds.Contains(player_to_add.ContentId);
        if (player_to_add.IsYourCharacter)
        {
            this.YourCharacters[player_to_add.Id] = player_to_add;
            return;
        }

        this.AllPlayers.Add(player_to_add);
        this.PlayersByGroup.Add(player_to_add, player_to_add.AssignedGroups.Select(g => g.Id));
        this.PlayersByTag.Add(player_to_add, player_to_add.AssignedTags.Select(t => t.Id));
        if (player_to_add.IsCurrent)
        {
            this.CurrentPlayers.Add(player_to_add);
        }
    }

    private void RemoveFromCaches(Player player_to_remove)
    {
        this.YourCharacters.Remove(player_to_remove.Id);
        this.AllPlayers.Remove(player_to_remove);
        this.CurrentPlayers.Remove(player_to_remove);
        this.PlayersByGroup.Remove(player_to_remove);
        this.PlayersByTag.Remove(player_to_remove);
    }

    #endregion
}
