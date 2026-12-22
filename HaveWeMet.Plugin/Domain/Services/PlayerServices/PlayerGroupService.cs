using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HaveWeMet;

public class PlayerGroupService
{
    #region Methods

    public static void AssignGroupsToPlayers(IReadOnlyCollection<Player> players, IReadOnlyCollection<GroupAssignment> assignments)
    {
        Task.Run(() =>
    {
        Plugin.PluginLog.Verbose("Entering PlayerGroupService.AssignGroupsToPlayers()");
        var anyPlayerJoined = false;
        foreach (var player in players)
        {
            foreach (var assignment in assignments)
            {
                anyPlayerJoined |= TryAddToGroup(player.Id, assignment.GroupId, assignment.Source);
            }
        }

        if (anyPlayerJoined)
        {
            ServiceContext.PlayerDataService.RecalculatePlayerRankings();
        }
    });
    }

    public static void AssignGroupToPlayer(int player_id, int group_id, GroupSource source)
    {
        Task.Run(() => AssignGroupsToPlayerSync(player_id, [group_id], source));
    }

    public static void AssignGroupsToPlayer(int player_id, IReadOnlyCollection<int> group_ids, GroupSource source)
    {
        Task.Run(() => AssignGroupsToPlayerSync(player_id, group_ids, source));
    }

    public static int CountPlayersAddedBy(int group_id, GroupSource source)
    {
        return RepositoryContext.PlayerGroupRepository.GetPlayerIdsAddedBy(group_id, source).Count;
    }

    public static void RemoveSourceFromAllPlayers(int group_id, GroupSource source)
    {
        Task.Run(() =>
    {
        Plugin.PluginLog.Verbose($"Entering PlayerGroupService.RemoveSourceFromAllPlayers(): {group_id}, {source}");
        foreach (var playerId in RepositoryContext.PlayerGroupRepository.GetPlayerIdsAddedBy(group_id, source))
        {
            RemoveSourceFromPlayerSync(playerId, group_id, source);
        }
    });
    }

    public static void RemoveSourceFromPlayer(int player_id, int group_id, GroupSource source)
    {
        Task.Run(() => RemoveSourceFromPlayerSync(player_id, group_id, source));
    }

    public static void RemovePlayerAddedGroups(int player_id)
    {
        Task.Run(() =>
    {
        Plugin.PluginLog.Verbose($"Entering PlayerGroupService.RemovePlayerAddedGroups(): {player_id}");
        var player = ServiceContext.PlayerDataService.GetPlayer(player_id);
        if (player == null)
        {
            return;
        }

        var playerAddedGroupIds = player.GroupLinks
            .Where(l => l.Source == GroupSource.Manual)
            .Select(l => l.GroupId)
            .ToList();

        foreach (var groupId in playerAddedGroupIds)
        {
            RemoveSourceFromPlayerSync(player_id, groupId, GroupSource.Manual);
        }
    });
    }

    public static void ConvertSourceToManual(int group_id, GroupSource source)
    {
        Task.Run(() =>
    {
        Plugin.PluginLog.Verbose($"Entering PlayerGroupService.ConvertSourceToManual(): {group_id}, {source}");
        var affectedPlayerIds = RepositoryContext.PlayerGroupRepository.GetPlayerIdsAddedBy(group_id, source);
        RepositoryContext.PlayerGroupRepository.ConvertSourceToManual(group_id, source);

        var convertedLink = new GroupAssignment(group_id, source);
        var playerAddedLink = new GroupAssignment(group_id, GroupSource.Manual);
        foreach (var playerId in affectedPlayerIds)
        {
            var player = ServiceContext.PlayerDataService.GetPlayer(playerId);
            if (player == null)
            {
                continue;
            }

            player.GroupLinks.Remove(convertedLink);
            if (!player.GroupLinks.Contains(playerAddedLink))
            {
                player.GroupLinks.Add(playerAddedLink);
            }

            ServiceContext.PlayerDataService.UpdatePlayer(player);
        }
    });
    }

    public static void DeletePlayerGroupsByGroupId(int group_id)
    {
        RepositoryContext.PlayerGroupRepository.DeletePlayerGroupsByGroupId(group_id);
    }

    public static void DeletePlayerGroupsByPlayerId(int player_id)
    {
        RepositoryContext.PlayerGroupRepository.DeletePlayerGroupsByPlayerId(player_id);
    }

    public static void SetPrimaryGroupId(Player player, Dictionary<int, int> group_ranks)
    {
        var primaryGroupId = 0;
        var highestRank = int.MaxValue;

        foreach (var assignedGroup in player.AssignedGroups)
        {
            if (!group_ranks.TryGetValue(assignedGroup.Id, out var rank))
            {
                continue;
            }

            if (rank >= highestRank)
            {
                continue;
            }

            highestRank = rank;
            primaryGroupId = assignedGroup.Id;
        }

        player.PrimaryGroupId = primaryGroupId;
    }

    private static void AssignGroupsToPlayerSync(int player_id, IReadOnlyCollection<int> group_ids, GroupSource source)
    {
        var joinedAnyGroup = false;
        foreach (var groupId in group_ids)
        {
            joinedAnyGroup |= TryAddToGroup(player_id, groupId, source);
        }

        if (joinedAnyGroup)
        {
            ServiceContext.PlayerDataService.RecalculatePlayerRankings();
        }
    }

    private static bool TryAddToGroup(int player_id, int group_id, GroupSource source)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerGroupService.TryAddToGroup(): {player_id}, {group_id}, {source}");
        var targetGroup = ServiceContext.GroupService.GetGroupById(group_id);
        if (targetGroup == null)
        {
            Plugin.PluginLog.Warning($"Group not found, groupId: {group_id}");
            return false;
        }

        var playerToAdd = ServiceContext.PlayerDataService.GetPlayer(player_id);
        if (playerToAdd == null)
        {
            Plugin.PluginLog.Warning($"Player not found, playerId: {player_id}");
            return false;
        }

        RepositoryContext.PlayerGroupRepository.AddSource(player_id, group_id, source);
        var link = new GroupAssignment(group_id, source);
        var isNewLink = !playerToAdd.GroupLinks.Contains(link);
        if (isNewLink)
        {
            playerToAdd.GroupLinks.Add(link);
        }

        if (playerToAdd.AssignedGroups.Any(c => c.Id == group_id))
        {
            if (isNewLink)
            {
                ServiceContext.PlayerDataService.UpdatePlayer(playerToAdd);
            }

            return false;
        }

        playerToAdd.AssignedGroups.Add(targetGroup);
        SavePrimaryGroup(playerToAdd);
        return true;
    }

    private static void RemoveSourceFromPlayerSync(int player_id, int group_id, GroupSource source)
    {
        var stillInGroup = RepositoryContext.PlayerGroupRepository.RemoveSourceAndCheckMembership(player_id, group_id, source);
        var syncedPlayer = ServiceContext.PlayerDataService.GetPlayer(player_id);
        if (syncedPlayer == null)
        {
            Plugin.PluginLog.Warning($"Player not found, playerId: {player_id}");
            return;
        }

        syncedPlayer.GroupLinks.Remove(new GroupAssignment(group_id, source));
        if (stillInGroup)
        {
            ServiceContext.PlayerDataService.UpdatePlayer(syncedPlayer);
            return;
        }

        syncedPlayer.GroupLinks.RemoveAll(link => link.GroupId == group_id);
        if (syncedPlayer.AssignedGroups.RemoveAll(c => c.Id == group_id) > 0)
        {
            SavePrimaryGroup(syncedPlayer);
            ServiceContext.PlayerDataService.RecalculatePlayerRankings();
        }
    }

    private static void SavePrimaryGroup(Player changed_player)
    {
        SetPrimaryGroupId(changed_player, ServiceContext.GroupService.GetGroupRanks());
        ServiceContext.PlayerDataService.UpdatePlayer(changed_player);
    }

    #endregion
}
