using Dalamud.Interface;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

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
        this.ReloadTagCache();
        this.SyncDefaultTags();
        this.ReloadTagCache();
        this.SeedStarterTags();
    }

    #endregion

    #region Methods

    public Tag? GetDefaultTag(TagType type, uint game_id)
    {
        return this.Cache.Values.FirstOrDefault(t => t.Type == type &&
                                                     t.GameId == game_id);
    }

    public Tag? GetOrCreateDefaultTag(TagType type, uint game_id)
    {
        var tag = this.GetDefaultTag(type, game_id);
        if (tag != null)
        {
            return tag;
        }

        tag = DefaultTagCatalog.Create(type, game_id);
        if (tag != null)
        {
            this.AddTagToCacheAndRepository(tag);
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
        this.UpdateTag(tag);
    }

    private void SyncDefaultTags()
    {
        try
        {
            var repository = RepositoryContext.TagRepository;
            var territoryIds = repository.GetEncounterTerritoryIds().ToList();
            var dutyTags = territoryIds.Select(DefaultTagCatalog.Duty)
                                       .OfType<Tag>();
            var areaTags = territoryIds.Select(DefaultTagCatalog.Area)
                                       .OfType<Tag>();
            var missingTags = DefaultTagCatalog.Jobs()
                .Concat(dutyTags)
                .Concat(areaTags)
                .Concat(DefaultTagCatalog.Markers())
                .Concat(FieldOpEvents.TagsForRecordedEvents())
                .Where(t => this.GetDefaultTag(t.Type, t.GameId) == null);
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

        if (this.GetTagByName(BlacklistedMeName) == null)
        {
            this.AddTagToCacheAndRepository(BlacklistedMeTag());
        }

        config.StarterTagsSeeded = true;
        ServiceContext.ConfigService.SaveConfig(config);
    }

    private static Tag BlacklistedMeTag()
    {
        return new()
        {
            Name = BlacklistedMeName,
            Description = BlacklistedMeDescription,
            IconType = TagIconType.FontAwesome,
            IconId = (uint)FontAwesomeIcon.Ban,
            Color = BlackUiColor,
        };
    }

    public void CreateTag(string name)
    {
        Plugin.PluginLog.Verbose($"Entering TagService.CreateTag(): {name}");
        this.AddTagToCacheAndRepository(new Tag
        {
            Name = name,
            Color = Sheets.GetRandomUiColor().Id,
        });
    }

    public PlayerFilter GetTagFilters()
    {
        return this.PlayerTagFilter;
    }

    public void UpdateTag(Tag tag)
    {
        this.UpdateTagInCacheAndRepository(tag);
        PlayerTagService.ClearRedundantVisibility(tag);
    }

    public List<Tag> GetAllTags()
    {
        return this.Cache.Values.ToList();
    }

    public Tag? GetTagByName(string name)
    {
        return this.Cache.Values.FirstOrDefault(t => t.Name == name);
    }

    public Tag? GetTagById(int id)
    {
        return this.Cache.Values.FirstOrDefault(t => t.Id == id);
    }

    public void DeleteTag(Tag tag)
    {
        Plugin.PluginLog.Verbose($"Entering TagService.DeleteTag(): {tag.Name}");
        if (tag.IsDefault)
        {
            return;
        }

        PlayerTagService.DeletePlayerTagsByTagId(tag.Id);
        RemoveFromClearSettings(tag.Id);
        this.DeleteTagFromCacheAndRepository(tag);
    }

    private void UpdateTagInCacheAndRepository(Tag tag)
    {
        if (this.Cache.TryGetValue(tag.Id, out var existingValue))
        {
            this.Cache.TryUpdate(tag.Id, tag, existingValue);
        }

        RepositoryContext.TagRepository.UpdateTag(tag);
        ServiceContext.PlayerDataService.RefreshAllPlayers();
    }

    private void AddTagToCacheAndRepository(Tag tag)
    {
        tag.Id = RepositoryContext.TagRepository.CreateTag(tag);
        this.Cache.TryAdd(tag.Id, tag);
        ServiceContext.PlayerCacheService.AddTag(tag.Id);
    }

    private static void RemoveFromClearSettings(int tag_id)
    {
        var config = ServiceContext.ConfigService.GetConfig();
        config.ClearTagIds(tag_id);
        DutySettings.Prune();
        ServiceContext.ConfigService.SaveConfig(config);
    }

    private void DeleteTagFromCacheAndRepository(Tag tag)
    {
        this.Cache.TryRemove(tag.Id, out _);
        RepositoryContext.TagRepository.DeleteTag(tag.Id);
    }

    private void ReloadTagCache()
    {
        this.ExecuteReloadCache(() =>
        {
            var tags = RepositoryContext.TagRepository.GetAllTags();
            if (tags == null)
            {
                this.Cache = new ConcurrentDictionary<int, Tag>();
                return;
            }

            var collection = new ConcurrentDictionary<int, Tag>(tags.ToDictionary(t => t.Id));

            this.Cache = collection;
            this.BuildTagFilters();
            this.BuildTagNames();
        });
    }

    private void BuildTagNames()
    {
        Plugin.PluginLog.Verbose("Entering TagService.BuildTagNames()");
        var tags = this.GetAllTags();
        this.TagNames = tags.Select(c => c.Name)
                            .ToList();
        this.TagNamesWithBlank = new List<string> { string.Empty }.Concat(this.TagNames)
                                                                  .ToList();
    }

    private void BuildTagFilters()
    {
        Plugin.PluginLog.Verbose("Entering TagService.BuildTagFilters()");
        var tagsByRank = this.GetAllTags().Where(t => !t.IsDefault)
                                          .ToList();
        var totalCategories = tagsByRank.Count;

        var tagFilterIds = tagsByRank.Select(t => t.Id)
                                     .Prepend(0)
                                     .ToList();
        var tagFilterNames = tagsByRank.Select(t => t.Name)
                                       .Prepend(AllTagsLabel)
                                       .ToList();

        this.PlayerTagFilter = new PlayerFilter
        {
            FilterIds = tagFilterIds,
            FilterNames = tagFilterNames,
            TotalFilters = totalCategories,
        };
    }

    #endregion
}
