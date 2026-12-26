using Dalamud.Interface;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace HaveWeMet;

public class TagService : CacheServiceBase<Tag>
{
    #region Fields

    private const uint BlackUiColor = 505;

    #endregion

    #region Properties

    private PlayerFilterChoices TagChoices { get; set; } = new();
    private Lock CreateTurn { get; } = new();

    #endregion

    #region Constructors

    public TagService()
    {
        this.ReloadTagCache();
        SafeAction.Run(this.CreateMissingDefaultTags, "Failed to sync default tags.");
        this.ReloadTagCache();
        var config = ServiceContext.ConfigService.GetConfig();
        if (!config.StarterTagsSeeded)
        {
            this.AddStarterTags();
            config.StarterTagsSeeded = true;
            ServiceContext.ConfigService.SaveConfig(config);
        }
    }

    #endregion

    #region Get

    public Tag? GetOrCreateDefaultTag(TagType type, uint game_id)
    {
        lock (this.CreateTurn)
        {
            var defaultTag = this.GetDefaultTag(type, game_id);
            if (defaultTag != null)
            {
                return defaultTag;
            }

            defaultTag = DefaultTagCatalog.Create(type, game_id);
            if (defaultTag != null)
            {
                this.AddTag(defaultTag);
            }

            return defaultTag;
        }
    }

    public Tag? GetDefaultTag(TagType type, uint game_id)
    {
        return this.Cache.Values.FirstOrDefault(t => t.Type == type && t.GameId == game_id);
    }

    public PlayerFilterChoices GetTagFilters() => this.TagChoices;

    public List<Tag> GetAllTags() => this.Cache.Values.ToList();

    public Tag? GetTagByName(string tag_name)
    {
        return this.Cache.Values.FirstOrDefault(t => t.Name == tag_name);
    }

    public Tag? GetTagById(int tag_id) => this.Cache.GetValueOrDefault(tag_id);

    #endregion

    #region Add

    private void CreateMissingDefaultTags()
    {
        var territoryIds = RepositoryContext.TagRepository.GetEncounterTerritoryIds().ToList();
        var defaultTags = territoryIds.Select(DefaultTagCatalog.Duty)
                                      .Concat(territoryIds.Select(DefaultTagCatalog.Area))
                                      .OfType<Tag>()
                                      .Concat(DefaultTagCatalog.Jobs())
                                      .Concat(DefaultTagCatalog.Markers())
                                      .Concat(FieldOpEvents.TagsForRecordedEvents());
        foreach (var missingTag in defaultTags.Where(t => this.GetDefaultTag(t.Type, t.GameId) == null))
        {
            RepositoryContext.TagRepository.CreateTag(missingTag);
        }

        RepositoryContext.TagRepository.LinkPlayersToJobTags();
        RepositoryContext.TagRepository.LinkPlayersToDutyTags();
    }

    public void CreateTag(string tag_name)
    {
        this.AddTag(new Tag
        {
            Name = tag_name,
            Color = Sheets.GetRandomTextColor().Id,
        });
    }

    private void AddStarterTags()
    {
        if (this.GetTagByName(Language.BlacklistedMeTag) == null)
        {
            this.AddTag(BlacklistedMeTag());
        }
    }

    private static Tag BlacklistedMeTag()
    {
        return new()
        {
            Name = Language.BlacklistedMeTag,
            Description = Language.BlacklistedMeTagDescription,
            IconType = TagIconType.FontAwesome,
            IconId = (uint)FontAwesomeIcon.Ban,
            Color = BlackUiColor,
        };
    }

    #endregion

    #region Update

    public void ResetDefaultTag(Tag tag_to_reset)
    {
        var original = DefaultTagCatalog.Create(tag_to_reset.Type, tag_to_reset.GameId);
        if (original != null)
        {
            tag_to_reset.Name = original.Name;
            tag_to_reset.Description = original.Description;
            tag_to_reset.Color = original.Color;
            tag_to_reset.IconType = original.IconType;
            tag_to_reset.IconId = original.IconId;
            tag_to_reset.IsHidden = false;
            this.UpdateTag(tag_to_reset);
        }
    }

    public void UpdateTag(Tag changed_tag)
    {
        if (this.Cache.ContainsKey(changed_tag.Id))
        {
            this.Cache[changed_tag.Id] = changed_tag;
        }

        RepositoryContext.TagRepository.UpdateTag(changed_tag);
        this.BuildTagFilters();
        PlayerTagService.ClearRedundantVisibility(changed_tag);
        ServiceContext.PlayerDataService.RefreshAllPlayers();
    }

    private void ReloadTagCache()
    {
        this.Cache = new ConcurrentDictionary<int, Tag>(RepositoryContext.TagRepository.GetAllTags().ToDictionary(t => t.Id));
        this.BuildTagFilters();
    }

    private void BuildTagFilters()
    {
        var customTags = this.GetAllTags().Where(t => !t.IsDefault)
                                          .ToList();

        this.TagChoices = new PlayerFilterChoices
        {
            FilterIds = customTags.Select(t => t.Id)
                                  .Prepend(0)
                                  .ToList(),
            FilterNames = customTags.Select(t => t.Name)
                                    .Prepend(Language.AllTags)
                                    .ToList(),
            TotalFilters = customTags.Count,
        };
    }

    #endregion

    #region Delete

    public void DeleteTag(Tag tag_to_delete)
    {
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
        this.BuildTagFilters();
        ServiceContext.PlayerDataService.RefreshAllPlayers();
    }

    #endregion

    #region Helpers

    private void AddTag(Tag new_tag)
    {
        new_tag.Id = RepositoryContext.TagRepository.CreateTag(new_tag);
        this.Cache.TryAdd(new_tag.Id, new_tag);
        this.BuildTagFilters();
    }

    #endregion
}
