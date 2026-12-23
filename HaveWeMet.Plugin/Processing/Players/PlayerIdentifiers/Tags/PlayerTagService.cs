using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public class PlayerTagService
{
    #region Get

    public static bool IsHidden(Tag tag, IReadOnlyDictionary<int, TagVisibility> overrides)
    {
        var visibility = overrides.GetValueOrDefault(tag.Id, TagVisibility.Inherit);
        return visibility == TagVisibility.Inherit ? tag.IsHidden : visibility == TagVisibility.Hide;
    }

    #endregion

    #region Add

    public static void AssignEncounterTags(int player_id, uint job_id, Territory encounter_territory)
    {
        AssignDefaultTag(player_id, TagType.Job, job_id);
        AssignDefaultTag(player_id, TagType.Duty, encounter_territory.TerritoryId);
    }

    private static void AssignDefaultTag(int player_id, TagType type, uint game_id)
    {
        var defaultTag = ServiceContext.TagService.GetOrCreateDefaultTag(type, game_id);
        if (defaultTag != null)
        {
            AssignTag(player_id, defaultTag.Id);
        }
    }

    public static void AssignTag(int player_id, int tag_id)
    {
        var assignedTag = ServiceContext.TagService.GetTagById(tag_id);
        if (assignedTag == null)
        {
            Plugin.PluginLog.Warning("Tag not found, cannot assign tag.");
            return;
        }

        var tags = ServiceContext.PlayerDataService.GetPlayer(player_id)?.AssignedTags ?? [];
        if (tags.All(t => t.Id != tag_id))
        {
            tags.Add(assignedTag);
            UpdateTags(player_id, tags);
            RepositoryContext.PlayerTagRepository.CreatePlayerTag(player_id, tag_id);
        }
    }

    #endregion

    #region Update

    public static void UpdateTags(int player_id, List<Tag> tags)
    {
        var taggedPlayer = ServiceContext.PlayerDataService.GetPlayer(player_id);
        if (taggedPlayer == null)
        {
            Plugin.PluginLog.Warning("Player not found, cannot update tags.");
            return;
        }

        taggedPlayer.AssignedTags = tags;
        ServiceContext.PlayerDataService.UpdatePlayer(taggedPlayer);
    }

    public static TagVisibility ToggleHidden(int player_id, Tag toggled_tag, IReadOnlyDictionary<int, TagVisibility> overrides)
    {
        var willHide = !IsHidden(toggled_tag, overrides);
        var visibility = willHide ? TagVisibility.Hide : TagVisibility.Show;
        if (willHide == toggled_tag.IsHidden)
        {
            visibility = TagVisibility.Inherit;
        }

        var tagVisibilities = ServiceContext.PlayerDataService.GetPlayer(player_id)?.TagVisibilities ?? [];
        tagVisibilities.Remove(toggled_tag.Id);
        if (visibility != TagVisibility.Inherit)
        {
            tagVisibilities[toggled_tag.Id] = visibility;
        }

        RepositoryContext.PlayerTagRepository.UpdateVisibility(player_id, toggled_tag.Id, visibility);
        return visibility;
    }

    public static void ClearRedundantVisibility(Tag changed_tag)
    {
        var redundant = changed_tag.IsHidden ? TagVisibility.Hide : TagVisibility.Show;
        RepositoryContext.PlayerTagRepository.ClearVisibilityMatching(changed_tag.Id, redundant);
        var players = ServiceContext.PlayerCacheService.GetPlayers(p => p.TagVisibilities.GetValueOrDefault(changed_tag.Id, TagVisibility.Inherit) == redundant);
        foreach (var taggedPlayer in players)
        {
            taggedPlayer.TagVisibilities.Remove(changed_tag.Id);
        }
    }

    #endregion

    #region Delete

    public static void UnassignTagsFromPlayer(int player_id)
    {
        if (ServiceContext.PlayerDataService.GetPlayer(player_id)?.AssignedTags.Count > 0)
        {
            UpdateTags(player_id, []);
            RepositoryContext.PlayerTagRepository.DeletePlayerTagByPlayerId(player_id);
        }
    }

    public static void UnassignTagFromPlayer(int player_id, int tag_id)
    {
        var taggedPlayer = ServiceContext.PlayerDataService.GetPlayer(player_id);
        if (taggedPlayer == null || taggedPlayer.AssignedTags.Count == 0)
        {
            Plugin.PluginLog.Warning("Player not found, cannot remove tag.");
            return;
        }

        taggedPlayer.AssignedTags.RemoveAll(t => t.Id == tag_id);
        taggedPlayer.TagVisibilities.Remove(tag_id);
        ServiceContext.PlayerDataService.UpdatePlayer(taggedPlayer);
        RepositoryContext.PlayerTagRepository.DeletePlayerTag(player_id, tag_id);
    }

    public static void DeletePlayerTagsByTagId(int tag_id) => RepositoryContext.PlayerTagRepository.DeletePlayerTag(tag_id);

    public static void DeletePlayerTagsByPlayerId(int player_id) => RepositoryContext.PlayerTagRepository.DeletePlayerTagByPlayerId(player_id);

    #endregion
}
