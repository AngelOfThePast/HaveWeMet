using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HaveWeMet;

public class GroupService : CacheServiceBase<Group>
{
    #region Properties

    private PlayerFilterChoices GroupChoices { get; set; } = new();

    #endregion

    #region Constructors

    public GroupService()
    {
        this.RefreshGroups();
    }

    #endregion

    #region Get

    public Group? GetSyncedGroup(int social_list_id)
    {
        return this.Cache.Values.FirstOrDefault(g => g.SocialListId == social_list_id);
    }

    public List<Group> GetGroups(bool include_dynamic = true)
    {
        return this.Cache.Values.Where(g => include_dynamic || g.SocialListId == 0)
                                .OrderBy(g => g.Rank)
                                .ToList();
    }

    public Dictionary<int, int> GetGroupRanks()
    {
        return this.GetSettingsGroups().ToDictionary(g => g.Id, g => g.Rank);
    }

    public List<Group> GetSettingsGroups()
    {
        return this.Cache.Values.Where(g => g.HasSettings)
                                .OrderBy(g => g.Rank)
                                .ToList();
    }

    public List<Group> GetPlainGroups()
    {
        return this.Cache.Values.Where(g => !g.HasSettings)
                                .OrderBy(g => g.Name, StringComparer.OrdinalIgnoreCase)
                                .ToList();
    }

    public List<PlayerConfig> GetSettingsConfigs(IEnumerable<int> group_ids)
    {
        return group_ids.Select(this.GetGroup)
                        .OfType<Group>()
                        .Where(g => g.HasSettings)
                        .OrderBy(g => g.Rank)
                        .Select(g => g.PlayerConfig)
                        .ToList();
    }

    public Group? GetGroup(int group_id) => this.Cache.GetValueOrDefault(group_id);

    public PlayerFilterChoices GetGroupFilters() => this.GroupChoices;

    #endregion

    #region Add

    public void CreateGroup(string group_name, int social_list_id = 0)
    {
        var newGroup = new Group
        {
            Rank = this.Cache.Values.Select(g => g.Rank).DefaultIfEmpty().Max() + 1,
            Name = group_name,
            SocialListId = social_list_id,
        };

        newGroup.Id = RepositoryContext.GroupRepository.CreateGroup(newGroup);
        newGroup.PlayerConfig = new PlayerConfig(PlayerConfigType.Group);
        this.Cache.TryAdd(newGroup.Id, newGroup);
        this.BuildGroupFilters();
        ServiceContext.PlayerDataService.RecalculatePlayerRankings();
    }

    #endregion

    #region Update

    public void ReorderSettingsGroups(IReadOnlyList<int> ordered_ids)
    {
        var settings = ordered_ids.Select(this.GetGroup)
                                  .OfType<Group>()
                                  .Where(g => g.HasSettings);
        this.ApplyRanks(settings.Concat(this.PlainGroupsByRank()));
    }

    public void MoveGroupToSettings(int group_id)
    {
        var movedGroup = this.GetGroup(group_id);
        if (movedGroup == null || movedGroup.HasSettings)
        {
            return;
        }

        var settings = this.GetSettingsGroups();
        movedGroup.HasSettings = true;
        this.ApplyRanks(settings.Append(movedGroup)
                                .Concat(this.PlainGroupsByRank()));
    }

    private void RefreshGroups()
    {
        var groups = RepositoryContext.GroupRepository.GetAllGroups();
        groups.ForEach(LoadGroupConfig);
        this.Cache = new ConcurrentDictionary<int, Group>(groups.ToDictionary(g => g.Id));
        this.BuildGroupFilters();
    }

    private static void LoadGroupConfig(Group loaded_group)
    {
        loaded_group.PlayerConfig = RepositoryContext.PlayerConfigRepository.GetPlayerConfigByGroupId(loaded_group.Id) ?? new PlayerConfig(PlayerConfigType.Group);
    }

    public void UpdateGroup(Group changed_group)
    {
        if (this.Cache.ContainsKey(changed_group.Id))
        {
            this.Cache[changed_group.Id] = changed_group;
        }

        RepositoryContext.GroupRepository.UpdateGroup(changed_group);
        this.BuildGroupFilters();
        foreach (var affectedPlayer in ServiceContext.PlayerCacheService.GetGroupPlayers(changed_group.Id))
        {
            ServiceContext.PlayerCacheService.PopulateDerivedFields(affectedPlayer);
        }
    }

    #endregion

    #region Delete

    public void RemoveGroupSettings(int group_id)
    {
        var plainGroup = this.GetGroup(group_id);
        if (plainGroup?.HasSettings != true)
        {
            return;
        }

        PlayerConfigService.DeletePlayerConfigByGroupId(group_id);
        plainGroup.PlayerConfig = new PlayerConfig(PlayerConfigType.Group);
        plainGroup.HasSettings = false;
        this.ApplyRanks(this.GetSettingsGroups().Append(plainGroup)
                                                .Concat(this.PlainGroupsByRank().Where(g => g.Id != group_id)));
    }

    // The group is gone from every list first, so nobody can be added to it while it is being deleted.
    public void DeleteGroup(Group group_to_delete)
    {
        this.Cache.TryRemove(group_to_delete.Id, out _);
        this.BuildGroupFilters();
        ServiceContext.ConfigService.GetConfig().ClearGroupIds(group_to_delete.Id);
        Task.Run(() => SafeAction.Run(() => this.DeleteGroupNow(group_to_delete), $"Failed to delete group {group_to_delete.Id}."));
    }

    private void DeleteGroupNow(Group group_to_delete)
    {
        foreach (var lowerGroup in this.GetGroups().Where(g => g.Rank > group_to_delete.Rank))
        {
            lowerGroup.Rank -= 1;
            this.UpdateGroup(lowerGroup);
        }

        PlayerGroupService.DeletePlayerGroupsByGroupId(group_to_delete.Id);
        PlayerConfigService.DeletePlayerConfigByGroupId(group_to_delete.Id);
        RepositoryContext.SocialListRepository.RemoveDefaultGroup(group_to_delete.Id);
        RepositoryContext.GroupRepository.DeleteGroup(group_to_delete.Id);
        DutySettings.Prune();
        ServiceContext.ConfigService.SaveConfig(ServiceContext.ConfigService.GetConfig());
        this.BuildGroupFilters();
        ServiceContext.PlayerDataService.ClearGroupFromPlayers(group_to_delete.Id);
        ServiceContext.PlayerDataService.RecalculatePlayerRankings();
    }

    #endregion

    #region Helpers

    private IEnumerable<Group> PlainGroupsByRank()
    {
        return this.Cache.Values.Where(g => !g.HasSettings)
                                .OrderBy(g => g.Rank)
                                .ToList();
    }

    private void ApplyRanks(IEnumerable<Group> ordered_groups)
    {
        var rank = 1;
        foreach (var rankedGroup in ordered_groups.ToList())
        {
            rankedGroup.Rank = rank++;
            this.UpdateGroup(rankedGroup);
        }

        ServiceContext.PlayerDataService.RecalculatePlayerRankings();
    }

    private void BuildGroupFilters()
    {
        var groupsByRank = this.GetGroups();

        this.GroupChoices = new PlayerFilterChoices
        {
            FilterIds = groupsByRank.Select(g => g.Id)
                                    .Prepend(0)
                                    .ToList(),
            FilterNames = groupsByRank.Select(g => g.Name)
                                      .Prepend(Language.AllGroups)
                                      .ToList(),
            TotalFilters = groupsByRank.Count,
        };
    }

    #endregion
}
