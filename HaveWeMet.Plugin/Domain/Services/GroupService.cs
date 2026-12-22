using System;
using System.Collections.Concurrent;
using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HaveWeMet;

public class GroupService : CacheServiceBase<Group>
{
    #region Fields

    private const string AllGroupsLabel = "All groups";
    private PlayerFilterChoices GroupChoices = new();
    private List<string> GroupNames = [];
    private List<string> GroupNamesWithBlank = [string.Empty];
    private List<string> GroupNamesExclDynamic = [string.Empty];
    private List<string> GroupNamesExclDynamicWithBlank  = [string.Empty];

    #endregion

    #region Constructors

    public GroupService()
    {
        this.ReloadGroupCache();
    }

    #endregion

    #region Methods

    public Group? GetGroup(int group_id)
    {
        return this.Cache.Values.FirstOrDefault(c => c.Id == group_id);
    }

    public Group? GetSyncedGroup(int social_list_id)
    {
        return this.Cache.Values.FirstOrDefault(c => c.SocialListId == social_list_id);
    }

    public List<Group> GetGroups(bool include_dynamic = true)
    {
        return include_dynamic
                   ? this.Cache.Values.OrderBy(c => c.Rank)
                                      .ToList()
                   : this.Cache.Values.Where(c => c.SocialListId == 0)
                                      .OrderBy(c => c.Rank)
                                      .ToList();
    }

    public Dictionary<int, int> GetGroupRanks()
    {
        return this.GetSettingsGroups().ToDictionary(c => c.Id, c => c.Rank);
    }

    public List<Group> GetSettingsGroups()
    {
        return this.Cache.Values.Where(c => c.HasSettings)
                                .OrderBy(c => c.Rank)
                                .ToList();
    }

    public List<Group> GetPlainGroups()
    {
        return this.Cache.Values.Where(c => !c.HasSettings)
                                .OrderBy(c => c.Name, StringComparer.OrdinalIgnoreCase)
                                .ToList();
    }

    public List<PlayerConfig> GetSettingsConfigs(IEnumerable<int> group_ids)
    {
        return group_ids.Select(this.GetGroupById)
                        .OfType<Group>()
                        .Where(c => c.HasSettings)
                        .OrderBy(c => c.Rank)
                        .Select(c => c.PlayerConfig)
                        .ToList();
    }

    public void ReorderSettingsGroups(IReadOnlyList<int> ordered_ids)
    {
        var settings = ordered_ids.Select(this.GetGroupById)
                                  .OfType<Group>()
                                  .Where(c => c.HasSettings);
        this.ApplyRanks(settings.Concat(this.PlainGroupsByRank()));
    }

    public void MoveGroupToSettings(int group_id)
    {
        var movedGroup = this.GetGroupById(group_id);
        if (movedGroup is not { HasSettings: false })
        {
            return;
        }

        var settings = this.GetSettingsGroups();
        movedGroup.HasSettings = true;
        this.ApplyRanks(settings.Append(movedGroup)
                                .Concat(this.PlainGroupsByRank()));
    }

    public void RemoveGroupSettings(int group_id)
    {
        var plainGroup = this.GetGroupById(group_id);
        if (plainGroup is not { HasSettings: true })
        {
            return;
        }

        PlayerConfigService.DeletePlayerConfigByGroupId(group_id);
        plainGroup.PlayerConfig = new PlayerConfig(PlayerConfigType.Group);
        plainGroup.HasSettings = false;
        this.ApplyRanks(this.GetSettingsGroups().Append(plainGroup)
                                                .Concat(this.PlainGroupsByRank().Where(c => c.Id != group_id)));
    }

    private IEnumerable<Group> PlainGroupsByRank()
    {
        return this.Cache.Values.Where(c => !c.HasSettings)
                                .OrderBy(c => c.Rank)
                                .ToList();
    }

    private void ApplyRanks(IEnumerable<Group> ordered_groups)
    {
        var rank = 1;
        foreach (var rankedGroup in ordered_groups.ToList())
        {
            rankedGroup.Rank = rank++;
            this.UpdateGroupInCacheAndRepository(rankedGroup);
        }

        ServiceContext.PlayerDataService.RecalculatePlayerRankings();
    }

    public PlayerFilterChoices GetGroupFilters()
    {
        return this.GroupChoices;
    }

    public void CreateGroup(string group_name, int social_list_id = 0)
    {
        Plugin.PluginLog.Verbose($"Entering GroupService.CreateGroup(): {group_name}");

        var rank = 1;
        var groups = this.GetGroups();
        if (groups.Count > 0)
        {
            var maxGroup = groups.Aggregate((m, c) => c.Id > m.Id ||
                                                      c.Rank > m.Rank ? c : m);
            rank += maxGroup.Rank;
        }

        var newGroup = new Group
        {
            Rank = rank,
            Name = group_name,
            SocialListId = social_list_id,
        };

        newGroup.Id = RepositoryContext.GroupRepository.CreateGroup(newGroup);
        newGroup.PlayerConfig = new PlayerConfig(PlayerConfigType.Group);
        PopulateDerivedFields(newGroup);
        this.Cache.TryAdd(newGroup.Id, newGroup);
        this.BuildGroupFilters();
        this.BuildGroupNames();
        ServiceContext.PlayerCacheService.AddGroup(newGroup.Id);
        ServiceContext.PlayerDataService.RecalculatePlayerRankings();
    }

    public void UpdateGroup(Group changed_group)
    {
        Plugin.PluginLog.Verbose($"Entering GroupService.UpdateGroup(): {changed_group.Name}");
        this.UpdateGroupInCacheAndRepository(changed_group);
    }

    public void DeleteGroup(Group group_to_delete)
    {
        Task.Run(() =>
    {
        Plugin.PluginLog.Verbose($"Entering GroupService.DeleteGroup(): {group_to_delete.Name}");
        var filteredGroups = this.GetGroups().Where(c => c.Rank > group_to_delete.Rank)
                                             .ToList();
        foreach (var filteredGroup in filteredGroups)
        {
            filteredGroup.Rank -= 1;
            this.UpdateGroup(filteredGroup);
        }

        PlayerGroupService.DeletePlayerGroupsByGroupId(group_to_delete.Id);
        PlayerConfigService.DeletePlayerConfigByGroupId(group_to_delete.Id);
        RepositoryContext.SocialListRepository.RemoveDefaultGroup(group_to_delete.Id);
        RepositoryContext.GroupRepository.DeleteGroup(group_to_delete.Id);
        var config = ServiceContext.ConfigService.GetConfig();
        config.ClearGroupIds(group_to_delete.Id);
        DutySettings.Prune();
        ServiceContext.ConfigService.SaveConfig(config);
        this.Cache.TryRemove(group_to_delete.Id, out _);
        ServiceContext.GroupService.RefreshGroups();
        ServiceContext.PlayerDataService.ClearGroupFromPlayers(group_to_delete.Id);
        ServiceContext.PlayerDataService.RecalculatePlayerRankings();
    });
    }

    public List<string> GetGroupNames(bool include_blank = true, bool include_dynamic = true)
    {
        if (include_dynamic)
        {
            return include_blank ? this.GroupNamesWithBlank : this.GroupNames;
        }

        return include_blank ? this.GroupNamesExclDynamicWithBlank : this.GroupNamesExclDynamic;
    }

    public void RefreshGroups()
    {
        Plugin.PluginLog.Verbose("GroupService.RefreshGroups()");
        this.ReloadGroupCache();
    }

    public Group? GetGroupByName(string group_name)
    {
        return this.Cache.Values.FirstOrDefault(c => c.Name.Equals(group_name, StringComparison.OrdinalIgnoreCase)) ?? null;
    }

    public Group? GetGroupById(int group_id)
    {
        this.Cache.TryGetValue(group_id, out var cachedGroup);
        return cachedGroup;
    }

    private static void PopulateDerivedFields(Group loaded_group)
    {
        if (loaded_group.Id == 0)
        {
            loaded_group.PlayerConfig = new PlayerConfig(PlayerConfigType.Group);
            return;
        }

        loaded_group.PlayerConfig = RepositoryContext.PlayerConfigRepository.GetPlayerConfigByGroupId(loaded_group.Id) ?? new PlayerConfig(PlayerConfigType.Group);
    }

    private void BuildGroupNames()
    {
        Plugin.PluginLog.Verbose("Entering GroupService.BuildGroupNames()");
        var groups = this.GetGroups();
        this.GroupNames = groups.Select(c => c.Name)
                                .ToList();
        this.GroupNamesWithBlank = new List<string> { string.Empty }.Concat(this.GroupNames)
                                                                    .ToList();
        this.GroupNamesExclDynamic = groups.Where(c => c.SocialListId == 0)
                                           .Select(c => c.Name)
                                           .ToList();
        this.GroupNamesExclDynamicWithBlank = new List<string> { string.Empty }.Concat(this.GroupNamesExclDynamic)
                                                                               .ToList();
    }

    private void BuildGroupFilters()
    {
        Plugin.PluginLog.Verbose("Entering GroupService.BuildGroupFilters()");
        var groupsByRank = this.GetGroups();

        this.GroupChoices = new PlayerFilterChoices
        {
            FilterIds = groupsByRank.Select(c => c.Id)
                                    .Prepend(0)
                                    .ToList(),
            FilterNames = groupsByRank.Select(c => c.Name)
                                      .Prepend(AllGroupsLabel)
                                      .ToList(),
            TotalFilters = groupsByRank.Count,
        };
    }

    private void ReloadGroupCache()
    {
        this.ExecuteReloadCache(() =>
    {
        var groups = RepositoryContext.GroupRepository.GetAllGroups();
        if (groups == null)
        {
            this.Cache = new ConcurrentDictionary<int, Group>();
        }

        var loadedGroups = new ConcurrentDictionary<int, Group>(groups!.ToDictionary(c => c.Id));

        foreach (var loadedGroup in loadedGroups.Values)
        {
            PopulateDerivedFields(loadedGroup);
        }

        this.Cache = loadedGroups;
        this.BuildGroupFilters();
        this.BuildGroupNames();
    });
    }

    private void UpdateGroupInCacheAndRepository(Group changed_group)
    {
        Plugin.PluginLog.Verbose($"Entering GroupService.UpdateGroupInCacheAndRepository(): {changed_group.Name}");

        if (this.Cache.TryGetValue(changed_group.Id, out var existingValue))
        {
            this.Cache.TryUpdate(changed_group.Id, changed_group, existingValue);
        }

        RepositoryContext.GroupRepository.UpdateGroup(changed_group);
        this.BuildGroupFilters();
        this.BuildGroupNames();
        foreach (var affectedPlayer in ServiceContext.PlayerCacheService.GetGroupPlayers(changed_group.Id))
        {
            ServiceContext.PlayerCacheService.PopulateDerivedFields(affectedPlayer);
        }
    }

    #endregion
}
