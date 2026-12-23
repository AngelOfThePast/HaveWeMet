using System;
using System.Collections.Generic;

namespace HaveWeMet;

public class PlayerListLoader
{
    #region Fields

    private const int CacheChunkSize = 100;
    private const int OneSecond = 1000;

    #endregion

    #region Properties

    private PluginConfig Config { get; }
    private Dictionary<int, List<Player>> PlayerCache { get; } = [];
    private Dictionary<string, int> PlayerCountCache { get; } = [];
    private string LastSearchInput { get; set; } = string.Empty;
    private long NextCacheClear { get; set; } = Environment.TickCount64;
    private bool IsCacheClearWaiting { get; set; }
    private int? ScrollTargetPlayerId { get; set; }

    #endregion

    #region Constructors

    public PlayerListLoader(PluginConfig plugin_config)
    {
        this.Config = plugin_config;
    }

    #endregion

    #region Actions

    public void ScrollTo(Player listed_player) => this.ScrollTargetPlayerId = listed_player.Id;

    // Runs at most once a second, since players nearby change constantly. What the user just did calls ClearCacheNow instead.
    public void ClearCache()
    {
        if (Environment.TickCount64 < this.NextCacheClear)
        {
            this.IsCacheClearWaiting = true;
        }
        else
        {
            this.ClearCacheNow();
        }
    }

    public void ClearCacheNow()
    {
        this.IsCacheClearWaiting = false;
        this.NextCacheClear = Environment.TickCount64 + OneSecond;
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

    #region Loading

    public int GetPlayersCount()
    {
        if (this.IsCacheClearWaiting && Environment.TickCount64 >= this.NextCacheClear)
        {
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
                cachedChunk = this.LoadPlayers(chunkStart, chunkEnd - chunkStart);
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

    public int? ConsumeScrollTargetIndex()
    {
        if (this.ScrollTargetPlayerId == null)
        {
            return null;
        }

        var targetPlayerId = this.ScrollTargetPlayerId.Value;
        this.ScrollTargetPlayerId = null;
        var index = this.LoadPlayers(0, this.GetPlayersCount()).FindIndex(p => p.Id == targetPlayerId);
        return index >= 0 ? index : null;
    }

    private List<Player> LoadPlayers(int start, int count)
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

    #endregion
}
