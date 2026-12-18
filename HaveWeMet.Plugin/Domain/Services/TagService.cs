using Dalamud.Interface;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Domain.Common;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public class TagService : CacheService<Tag>
{
    #region Fields

    private const string AllTagsLabel = "All tags";
    private const string BlacklistedMeName = "Has me blacklisted";
    private const string BlacklistedMeDescription = "This player has you on their blacklist.";
    private const uint BlackUiColor = 505;
    private PlayerFilter PlayerTagFilter = new();
    private List<string> TagNames = [];
    private List<string> TagNamesWithBlank = [string.Empty];

    #endregion

    #region Constructors

    public TagService()
    {
        ReloadTagCache();
        SyncDefaultTags();
        ReloadTagCache();
        SeedStarterTags();
    }

    #endregion

    #region Methods

    public Tag? GetDefaultTag(TagType type, uint gameId) =>
        Cache.Values.FirstOrDefault(tag => tag.Type == type && tag.GameId == gameId);

    public Tag? GetOrCreateDefaultTag(TagType type, uint gameId)
    {
        var tag = GetDefaultTag(type, gameId);
        if (tag != null)
        {
            return tag;
        }

        tag = DefaultTagCatalog.Create(type, gameId);
        if (tag != null)
        {
            AddTagToCacheAndRepository(tag);
        }

        return tag;
    }

    public void ResetDefaultTag(Tag tag)
    {
        var original = DefaultTagCatalog.Create(tag.Type, tag.GameId);
        if (original == null)
        {
            return;
        }

        tag.Name = original.Name;
        tag.Description = original.Description;
        tag.Color = original.Color;
        tag.IconType = original.IconType;
        tag.IconId = original.IconId;
        tag.IsHidden = false;
        UpdateTag(tag);
    }

    private void SyncDefaultTags()
    {
        try
        {
            var repository = RepositoryContext.TagRepository;
            var territoryIds = repository.GetEncounterTerritoryIds().ToList();
            var dutyTags = territoryIds.Select(DefaultTagCatalog.Duty).OfType<Tag>();
            var areaTags = territoryIds.Select(DefaultTagCatalog.Area).OfType<Tag>();
            var missingTags = DefaultTagCatalog.Jobs()
                .Concat(dutyTags)
                .Concat(areaTags)
                .Concat(DefaultTagCatalog.Markers())
                .Concat(FieldOpEvents.TagsForRecordedEvents())
                .Where(tag => GetDefaultTag(tag.Type, tag.GameId) == null);
            foreach (var tag in missingTags)
            {
                repository.CreateTag(tag);
            }

            repository.LinkPlayersToJobTags();
            repository.LinkPlayersToDutyTags();
        }
        catch (System.Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to sync default tags.");
        }
    }

    private void SeedStarterTags()
    {
        var config = ServiceContext.ConfigService.GetConfig();
        if (config.StarterTagsSeeded)
        {
            return;
        }

        if (GetTagByName(BlacklistedMeName) == null)
        {
            AddTagToCacheAndRepository(BlacklistedMeTag());
        }

        config.StarterTagsSeeded = true;
        ServiceContext.ConfigService.SaveConfig(config);
    }

    private static Tag BlacklistedMeTag() => new()
    {
        Name = BlacklistedMeName,
        Description = BlacklistedMeDescription,
        IconType = TagIconType.FontAwesome,
        IconId = (uint)FontAwesomeIcon.Ban,
        Color = BlackUiColor,
    };

    public void CreateTag(string name)
    {
        Plugin.PluginLog.Verbose($"Entering TagService.CreateTag(): {name}");
        AddTagToCacheAndRepository(new Tag
        {
            Name = name,
            Color = Sheets.GetRandomUiColor().Id,
        });
    }

    public PlayerFilter GetTagFilters() =>
        PlayerTagFilter;

    public void UpdateTag(Tag tag)
    {
        UpdateTagInCacheAndRepository(tag);
        PlayerTagService.ClearRedundantVisibility(tag);
    }

    public List<Tag> GetAllTags() =>
        Cache.Values.ToList();

    public Tag? GetTagByName(string name) =>
        Cache.Values.FirstOrDefault(tag => tag.Name == name);

    public Tag? GetTagById(int id) =>
        Cache.Values.FirstOrDefault(tag => tag.Id == id);

    public void DeleteTag(Tag tag)
    {
        Plugin.PluginLog.Verbose($"Entering TagService.DeleteTag(): {tag.Name}");
        if (tag.IsDefault)
        {
            return;
        }

        PlayerTagService.DeletePlayerTagsByTagId(tag.Id);
        RemoveFromClearSettings(tag.Id);
        DeleteTagFromCacheAndRepository(tag);
    }

    private void UpdateTagInCacheAndRepository(Tag tag)
    {
        if (Cache.TryGetValue(tag.Id, out var existingValue))
        {
            Cache.TryUpdate(tag.Id, tag, existingValue);
        }

        RepositoryContext.TagRepository.UpdateTag(tag);
        ServiceContext.PlayerDataService.RefreshAllPlayers();
    }

    private void AddTagToCacheAndRepository(Tag tag)
    {
        tag.Id = RepositoryContext.TagRepository.CreateTag(tag);
        Cache.TryAdd(tag.Id, tag);
        ServiceContext.PlayerCacheService.AddTag(tag.Id);
    }

    private static void RemoveFromClearSettings(int tagId)
    {
        var config = ServiceContext.ConfigService.GetConfig();
        config.ClearTagIds(tagId);
        DutySettings.Prune();
        ServiceContext.ConfigService.SaveConfig(config);
    }

    private void DeleteTagFromCacheAndRepository(Tag tag)
    {
        Cache.TryRemove(tag.Id, out _);
        RepositoryContext.TagRepository.DeleteTag(tag.Id);
    }

    private void ReloadTagCache() =>
        ExecuteReloadCache(() =>
        {
            var tags = RepositoryContext.TagRepository.GetAllTags();
            if (tags == null)
            {
                Cache = new ConcurrentDictionary<int, Tag>();
                return;
            }

            var collection = new ConcurrentDictionary<int, Tag>(tags.ToDictionary(tag => tag.Id));

            Cache = collection;
            BuildTagFilters();
            BuildTagNames();
        });

    private void BuildTagNames()
    {
        Plugin.PluginLog.Verbose("Entering TagService.BuildTagNames()");
        var tags = GetAllTags();
        TagNames = tags.Select(cat => cat.Name).ToList();
        TagNamesWithBlank = new List<string> { string.Empty }.Concat(TagNames).ToList();
    }

    private void BuildTagFilters()
    {
        Plugin.PluginLog.Verbose("Entering TagService.BuildTagFilters()");
        var tagsByRank = GetAllTags().Where(tag => !tag.IsDefault).ToList();
        var totalCategories = tagsByRank.Count;

        var tagFilterIds = tagsByRank.Select(tag => tag.Id).Prepend(0).ToList();
        var tagFilterNames = tagsByRank.Select(tag => tag.Name).Prepend(AllTagsLabel).ToList();

        PlayerTagFilter = new PlayerFilter
        {
            FilterIds = tagFilterIds,
            FilterNames = tagFilterNames,
            TotalFilters = totalCategories,
        };
    }

    #endregion
}
