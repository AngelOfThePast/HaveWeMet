using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public class PlayerTagService
{
    #region Methods

    public static void UpdateTags(int player_id, List<Tag> tags)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerTagService.UpdateTags(), playerId: {player_id}, tags: {tags.Count}");
        var player = ServiceContext.PlayerDataService.GetPlayer(player_id);
        if (player == null)
        {
            Plugin.PluginLog.Warning("Player not found, cannot update tags.");
            return;
        }

        player.AssignedTags = tags;
        ServiceContext.PlayerDataService.UpdatePlayer(player);
    }

    public static void UnassignTagsFromPlayer(int player_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerTagService.UnassignTagsFromPlayer(), playerId: {player_id}");
        var tags = ServiceContext.PlayerDataService.GetPlayer(player_id)?.AssignedTags;
        if (tags == null ||
            tags.Count == 0)
        {
            Plugin.PluginLog.Warning("Player not found, cannot remove tag.");
            return;
        }

        tags = [];
        UpdateTags(player_id, tags);
        RepositoryContext.PlayerTagRepository.DeletePlayerTagByPlayerId(player_id);
    }

    public static void UnassignTagFromPlayer(int player_id, int tag_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerTagService.UnassignTagFromPlayer(), playerId: {player_id}, tagId: {tag_id}");
        var tags = ServiceContext.PlayerDataService.GetPlayer(player_id)?.AssignedTags;
        if (tags == null ||
            tags.Count == 0)
        {
            Plugin.PluginLog.Warning("Player not found, cannot remove tag.");
            return;
        }

        tags.RemoveAll(t => t.Id == tag_id);
        ServiceContext.PlayerDataService.GetPlayer(player_id)?.TagVisibilities.Remove(tag_id);
        UpdateTags(player_id, tags);
        RepositoryContext.PlayerTagRepository.DeletePlayerTag(player_id, tag_id);
    }

    public static bool IsHidden(Tag tag, IReadOnlyDictionary<int, TagVisibility> overrides)
    {
        return overrides.TryGetValue(tag.Id, out var visibility) &&
               visibility != TagVisibility.Inherit
            ? visibility == TagVisibility.Hide
            : tag.IsHidden;
    }

    public static TagVisibility ToggleHidden(int player_id, Tag tag, IReadOnlyDictionary<int, TagVisibility> overrides)
    {
        var hide = !IsHidden(tag, overrides);
        var visibility = hide == tag.IsHidden ? TagVisibility.Inherit : hide ? TagVisibility.Hide : TagVisibility.Show;
        var player = ServiceContext.PlayerDataService.GetPlayer(player_id);
        if (visibility == TagVisibility.Inherit)
        {
            player?.TagVisibilities.Remove(tag.Id);
        }
        else if (player != null)
        {
            player.TagVisibilities[tag.Id] = visibility;
        }

        RepositoryContext.PlayerTagRepository.UpdateVisibility(player_id, tag.Id, visibility);
        return visibility;
    }

    public static void ClearRedundantVisibility(Tag tag)
    {
        var redundant = tag.IsHidden ? TagVisibility.Hide : TagVisibility.Show;
        RepositoryContext.PlayerTagRepository.ClearVisibilityMatching(tag.Id, redundant);
        var players = ServiceContext.PlayerCacheService.GetPlayers(player =>
            player.TagVisibilities.TryGetValue(tag.Id, out var visibility) &&
            visibility == redundant);
        foreach (var player in players)
        {
            player.TagVisibilities.Remove(tag.Id);
        }
    }

    public static void AssignTag(int player_id, int tag_id)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerTagService.AssignTag(), playerId: {player_id}, tagId: {tag_id}");
        var tag = ServiceContext.TagService.GetTagById(tag_id);
        if (tag == null)
        {
            Plugin.PluginLog.Warning("Tag not found, cannot assign tag.");
            return;
        }

        var tags = ServiceContext.PlayerDataService.GetPlayer(player_id)?.AssignedTags ?? [];
        if (tags.Any(a => a.Id == tag_id))
        {
            return;
        }

        tags.Add(tag);
        UpdateTags(player_id, tags);
        RepositoryContext.PlayerTagRepository.CreatePlayerTag(player_id, tag_id);
    }

    public static void AssignEncounterTags(int player_id, uint job_id, LocationData location)
    {
        AssignDefaultTag(player_id, TagType.Job, job_id);
        AssignDefaultTag(player_id, TagType.Duty, location.TerritoryId);
    }

    private static void AssignDefaultTag(int player_id, TagType type, uint game_id)
    {
        var tag = ServiceContext.TagService.GetOrCreateDefaultTag(type, game_id);
        if (tag != null)
        {
            AssignTag(player_id, tag.Id);
        }
    }

    public static void DeletePlayerTagsByTagId(int tag_id)
    {
        RepositoryContext.PlayerTagRepository.DeletePlayerTag(tag_id);
    }

    public static void DeletePlayerTagsByPlayerId(int player_id)
    {
        RepositoryContext.PlayerTagRepository.DeletePlayerTagByPlayerId(player_id);
    }

    #endregion
}
