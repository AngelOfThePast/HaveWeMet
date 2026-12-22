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
            foreach (var missingTag in missingTags)
            {
                repository.CreateTag(missingTag);
            }

            repository.LinkPlayersToJobTags();
            repository.LinkPlayersToDutyTags();
        }
        catch (System.Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Failed to sync default tags.");
        }

        this.ReloadTagCache();

        var config = ServiceContext.ConfigService.GetConfig();
        if (!config.StarterTagsSeeded)
        {
            if (this.GetTagByName(BlacklistedMeName) == null)
            {
                this.AddTagToCacheAndRepository(BlacklistedMeTag());
            }

            config.StarterTagsSeeded = true;
            ServiceContext.ConfigService.SaveConfig(config);
        }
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
        var defaultTag = this.GetDefaultTag(type, game_id);
        if (defaultTag != null)
        {
            return defaultTag;
        }

        defaultTag = DefaultTagCatalog.Create(type, game_id);
        if (defaultTag != null)
        {
            this.AddTagToCacheAndRepository(defaultTag);
        }

        return defaultTag;
    }

    public void ResetDefaultTag(Tag tag_to_reset)
    {
        var original = DefaultTagCatalog.Create(tag_to_reset.Type, tag_to_reset.GameId);
        if (original == null)
        {
            return;
        }

        tag_to_reset.Name = original.Name;
        tag_to_reset.Description = original.Description;
        tag_to_reset.Color = original.Color;
        tag_to_reset.IconType = original.IconType;
        tag_to_reset.IconId = original.IconId;
        tag_to_reset.IsHidden = false;
        this.UpdateTag(tag_to_reset);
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

    public void CreateTag(string tag_name)
    {
        Plugin.PluginLog.Verbose($"Entering TagService.CreateTag(): {tag_name}");
        this.AddTagToCacheAndRepository(new Tag
        {
            Name = tag_name,
            Color = Sheets.GetRandomTextColor().Id,
        });
    }

    public PlayerFilter GetTagFilters()
    {
        return this.PlayerTagFilter;
    }

    public void UpdateTag(Tag changed_tag)
    {
        if (this.Cache.TryGetValue(changed_tag.Id, out var existingValue))
        {
            this.Cache.TryUpdate(changed_tag.Id, changed_tag, existingValue);
        }

        RepositoryContext.TagRepository.UpdateTag(changed_tag);
        ServiceContext.PlayerDataService.RefreshAllPlayers();

        PlayerTagService.ClearRedundantVisibility(changed_tag);
    }

    public List<Tag> GetAllTags()
    {
        return this.Cache.Values.ToList();
    }

    public Tag? GetTagByName(string tag_name)
    {
        return this.Cache.Values.FirstOrDefault(t => t.Name == tag_name);
    }

    public Tag? GetTagById(int tag_id)
    {
        return this.Cache.Values.FirstOrDefault(t => t.Id == tag_id);
    }

    public void DeleteTag(Tag tag_to_delete)
    {
        Plugin.PluginLog.Verbose($"Entering TagService.DeleteTag(): {tag_to_delete.Name}");
        if (tag_to_delete.IsDefault)
        {
            return;
        }

        PlayerTagService.DeletePlayerTagsByTagId(tag_to_delete.Id);

        var config = ServiceContext.ConfigService.GetConfig();
        config.ClearTagIds(tag_to_delete.Id);
        DutySettings.Prune();
        ServiceContext.ConfigService.SaveConfig(config);

        this.Cache.TryRemove(tag_to_delete.Id, out _);
        RepositoryContext.TagRepository.DeleteTag(tag_to_delete.Id);
    }

    private void AddTagToCacheAndRepository(Tag new_tag)
    {
        new_tag.Id = RepositoryContext.TagRepository.CreateTag(new_tag);
        this.Cache.TryAdd(new_tag.Id, new_tag);
        ServiceContext.PlayerCacheService.AddTag(new_tag.Id);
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
