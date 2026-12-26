using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace HaveWeMet;

public static class PlayerGroupService
{
    #region Properties

    private static Lock TurnLock { get; } = new();

    private static Task LastChange { get; set; } = Task.CompletedTask;

    #endregion

    #region Get

    public static int CountPlayersAddedBy(int group_id, GroupSource source)
    {
        return RepositoryContext.PlayerGroupRepository.GetPlayerIdsAddedBy(group_id, source).Count;
    }

    #endregion

    #region Add

    public static void AssignGroupsToPlayers(IReadOnlyCollection<Player> players, IReadOnlyCollection<GroupAssignment> assignments)
    {
        RunInTurn(() => AssignNow(players.Select(p => p.Id).ToList(), assignments));
    }

    public static void AssignGroupToPlayer(int player_id, int group_id, GroupSource source)
    {
        AssignGroupsToPlayer(player_id, [group_id], source);
    }

    public static void AssignGroupsToPlayer(int player_id, IReadOnlyCollection<int> group_ids, GroupSource source)
    {
        var assignments = group_ids.Select(g => new GroupAssignment(g, source))
                                   .ToList();
        RunInTurn(() => AssignNow([player_id], assignments));
    }

    private static void AssignNow(IReadOnlyCollection<int> player_ids, IReadOnlyCollection<GroupAssignment> assignments)
    {
        var hasAnyJoined = false;
        foreach (var playerId in player_ids)
        {
            foreach (var assignment in assignments)
            {
                hasAnyJoined |= TryAddToGroup(playerId, assignment.GroupId, assignment.Source);
            }
        }

        if (hasAnyJoined)
        {
            ServiceContext.PlayerDataService.RecalculatePlayerRankings();
        }
    }

    private static bool TryAddToGroup(int player_id, int group_id, GroupSource source)
    {
        var targetGroup = ServiceContext.GroupService.GetGroup(group_id);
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
            playerToAdd.GroupLinks = [.. playerToAdd.GroupLinks, link];
        }

        var isInGroup = playerToAdd.AssignedGroups.Any(g => g.Id == group_id);
        if (!isInGroup)
        {
            playerToAdd.AssignedGroups = [.. playerToAdd.AssignedGroups, targetGroup];
            SavePrimaryGroup(playerToAdd);
        }
        else if (isNewLink)
        {
            ServiceContext.PlayerDataService.UpdatePlayer(playerToAdd);
        }

        return !isInGroup;
    }

    #endregion

    #region Update

    public static void ConvertSourceToManual(int group_id, GroupSource source)
    {
        RunInTurn(() =>
        {
            var affectedPlayerIds = RepositoryContext.PlayerGroupRepository.GetPlayerIdsAddedBy(group_id, source);
            RepositoryContext.PlayerGroupRepository.ConvertSourceToManual(group_id, source);
            var affectedPlayers = affectedPlayerIds.Select(ServiceContext.PlayerDataService.GetPlayer)
                                                   .OfType<Player>();
            foreach (var affectedPlayer in affectedPlayers)
            {
                var playerAddedLink = new GroupAssignment(group_id, GroupSource.Manual);
                affectedPlayer.GroupLinks = affectedPlayer.GroupLinks.Where(l => l != new GroupAssignment(group_id, source) && l != playerAddedLink)
                                                                     .Append(playerAddedLink)
                                                                     .ToList();
                ServiceContext.PlayerDataService.UpdatePlayer(affectedPlayer);
            }
        });
    }

    public static void SetPrimaryGroupId(Player player, Dictionary<int, int> group_ranks)
    {
        player.PrimaryGroupId = player.AssignedGroups.Where(g => group_ranks.ContainsKey(g.Id))
                                                     .MinBy(g => group_ranks[g.Id])?.Id ?? 0;
    }

    #endregion

    #region Delete

    public static void RemoveSourceFromAllPlayers(int group_id, GroupSource source)
    {
        RunInTurn(() =>
        {
            foreach (var playerId in RepositoryContext.PlayerGroupRepository.GetPlayerIdsAddedBy(group_id, source))
            {
                RemoveSourceNow(playerId, group_id, source);
            }
        });
    }

    public static void RemoveSourceFromPlayer(int player_id, int group_id, GroupSource source)
    {
        RunInTurn(() => RemoveSourceNow(player_id, group_id, source));
    }

    public static void RemovePlayerAddedGroups(int player_id)
    {
        RunInTurn(() =>
        {
            var groupLinks = ServiceContext.PlayerDataService.GetPlayer(player_id)?.GroupLinks ?? [];
            foreach (var playerAddedLink in groupLinks.Where(l => l.Source == GroupSource.Manual).ToList())
            {
                RemoveSourceNow(player_id, playerAddedLink.GroupId, GroupSource.Manual);
            }
        });
    }

    private static void RemoveSourceNow(int player_id, int group_id, GroupSource source)
    {
        var stillInGroup = RepositoryContext.PlayerGroupRepository.RemoveSourceAndCheckMembership(player_id, group_id, source);
        var syncedPlayer = ServiceContext.PlayerDataService.GetPlayer(player_id);
        if (syncedPlayer == null)
        {
            Plugin.PluginLog.Warning($"Player not found, playerId: {player_id}");
            return;
        }

        var removedLink = new GroupAssignment(group_id, source);
        syncedPlayer.GroupLinks = syncedPlayer.GroupLinks.Where(l => l != removedLink && (stillInGroup || l.GroupId != group_id))
                                                         .ToList();
        if (stillInGroup)
        {
            ServiceContext.PlayerDataService.UpdatePlayer(syncedPlayer);
            return;
        }

        if (syncedPlayer.AssignedGroups.Any(g => g.Id == group_id))
        {
            syncedPlayer.AssignedGroups = syncedPlayer.AssignedGroups.Where(g => g.Id != group_id)
                                                                     .ToList();
            SavePrimaryGroup(syncedPlayer);
            ServiceContext.PlayerDataService.RecalculatePlayerRankings();
        }
    }

    public static void DeletePlayerGroupsByGroupId(int group_id) => RepositoryContext.PlayerGroupRepository.DeletePlayerGroupsByGroupId(group_id);

    #endregion

    #region Helpers

    private static void RunInTurn(Action change)
    {
        lock (TurnLock)
        {
            LastChange = LastChange.ContinueWith(_ => SafeAction.Run(change, "Failed to change a player's groups."), TaskScheduler.Default);
        }
    }

    private static void SavePrimaryGroup(Player changed_player)
    {
        SetPrimaryGroupId(changed_player, ServiceContext.GroupService.GetGroupRanks());
        ServiceContext.PlayerDataService.UpdatePlayer(changed_player);
    }

    #endregion
}
