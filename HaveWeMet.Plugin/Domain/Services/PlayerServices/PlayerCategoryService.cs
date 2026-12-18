using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;
using System.Threading.Tasks;

namespace HaveWeMet.Domain;

public class PlayerCategoryService
{
    #region Methods

    public static void AssignCategoriesToPlayers(IReadOnlyCollection<Player> players, IReadOnlyCollection<GroupAssignment> assignments) => Task.Run(() =>
    {
        Plugin.PluginLog.Verbose("Entering PlayerCategoryService.AssignCategoriesToPlayers()");
        var anyPlayerJoined = false;
        foreach (var player in players)
        {
            foreach (var assignment in assignments)
            {
                anyPlayerJoined |= TryAddToGroup(player.Id, assignment.CategoryId, assignment.Source);
            }
        }

        if (anyPlayerJoined)
        {
            ServiceContext.PlayerDataService.RecalculatePlayerRankings();
        }
    });

    public static void AssignCategoryToPlayer(int playerId, int categoryId, GroupSource source) =>
        Task.Run(() => AssignCategoriesToPlayerSync(playerId, [categoryId], source));

    public static void AssignCategoriesToPlayer(int playerId, IReadOnlyCollection<int> categoryIds, GroupSource source) =>
        Task.Run(() => AssignCategoriesToPlayerSync(playerId, categoryIds, source));

    public static int CountPlayersAddedBy(int categoryId, GroupSource source) =>
        RepositoryContext.PlayerCategoryRepository.GetPlayerIdsAddedBy(categoryId, source).Count;

    public static void RemoveSourceFromAllPlayers(int categoryId, GroupSource source) => Task.Run(() =>
    {
        Plugin.PluginLog.Verbose($"Entering PlayerCategoryService.RemoveSourceFromAllPlayers(): {categoryId}, {source}");
        foreach (var playerId in RepositoryContext.PlayerCategoryRepository.GetPlayerIdsAddedBy(categoryId, source))
        {
            RemoveSourceFromPlayerSync(playerId, categoryId, source);
        }
    });

    public static void RemoveSourceFromPlayer(int playerId, int categoryId, GroupSource source) =>
        Task.Run(() => RemoveSourceFromPlayerSync(playerId, categoryId, source));

    public static void RemovePlayerAddedGroups(int playerId) => Task.Run(() =>
    {
        Plugin.PluginLog.Verbose($"Entering PlayerCategoryService.RemovePlayerAddedGroups(): {playerId}");
        var player = ServiceContext.PlayerDataService.GetPlayer(playerId);
        if (player == null)
        {
            return;
        }

        var playerAddedGroupIds = player.GroupLinks
            .Where(link => link.Source == GroupSource.Manual)
            .Select(link => link.CategoryId)
            .ToList();

        foreach (var categoryId in playerAddedGroupIds)
        {
            RemoveSourceFromPlayerSync(playerId, categoryId, GroupSource.Manual);
        }
    });

    public static void ConvertSourceToManual(int categoryId, GroupSource source) => Task.Run(() =>
    {
        Plugin.PluginLog.Verbose($"Entering PlayerCategoryService.ConvertSourceToManual(): {categoryId}, {source}");
        var affectedPlayerIds = RepositoryContext.PlayerCategoryRepository.GetPlayerIdsAddedBy(categoryId, source);
        RepositoryContext.PlayerCategoryRepository.ConvertSourceToManual(categoryId, source);

        var convertedLink = new GroupAssignment(categoryId, source);
        var playerAddedLink = new GroupAssignment(categoryId, GroupSource.Manual);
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

    public static void DeletePlayerCategoryByCategoryId(int categoryId) => RepositoryContext.PlayerCategoryRepository.DeletePlayerCategoryByCategoryId(categoryId);

    public static void DeletePlayerCategoryByPlayerId(int playerId) => RepositoryContext.PlayerCategoryRepository.DeletePlayerCategoryByPlayerId(playerId);

    public static void SetPrimaryCategoryId(Player player, Dictionary<int, int> categoryRanks) => player.PrimaryCategoryId = GetPrimaryCategoryId(player, categoryRanks);

    private static void AssignCategoriesToPlayerSync(int playerId, IReadOnlyCollection<int> categoryIds, GroupSource source)
    {
        var joinedAnyGroup = false;
        foreach (var categoryId in categoryIds)
        {
            joinedAnyGroup |= TryAddToGroup(playerId, categoryId, source);
        }

        if (joinedAnyGroup)
        {
            ServiceContext.PlayerDataService.RecalculatePlayerRankings();
        }
    }

    private static bool TryAddToGroup(int playerId, int categoryId, GroupSource source)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerCategoryService.TryAddToGroup(): {playerId}, {categoryId}, {source}");
        var category = ServiceContext.CategoryService.GetCategoryById(categoryId);
        if (category == null)
        {
            Plugin.PluginLog.Warning($"Category not found, categoryId: {categoryId}");
            return false;
        }

        var player = ServiceContext.PlayerDataService.GetPlayer(playerId);
        if (player == null)
        {
            Plugin.PluginLog.Warning($"Player not found, playerId: {playerId}");
            return false;
        }

        RepositoryContext.PlayerCategoryRepository.AddSource(playerId, categoryId, source);
        var link = new GroupAssignment(categoryId, source);
        var isNewLink = !player.GroupLinks.Contains(link);
        if (isNewLink)
        {
            player.GroupLinks.Add(link);
        }

        if (player.AssignedCategories.Any(c => c.Id == categoryId))
        {
            if (isNewLink)
            {
                ServiceContext.PlayerDataService.UpdatePlayer(player);
            }

            return false;
        }

        player.AssignedCategories.Add(category);
        SavePrimaryCategory(player);
        return true;
    }

    private static void RemoveSourceFromPlayerSync(int playerId, int categoryId, GroupSource source)
    {
        var stillInGroup = RepositoryContext.PlayerCategoryRepository.RemoveSourceAndCheckMembership(playerId, categoryId, source);
        var player = ServiceContext.PlayerDataService.GetPlayer(playerId);
        if (player == null)
        {
            Plugin.PluginLog.Warning($"Player not found, playerId: {playerId}");
            return;
        }

        player.GroupLinks.Remove(new GroupAssignment(categoryId, source));
        if (stillInGroup)
        {
            ServiceContext.PlayerDataService.UpdatePlayer(player);
            return;
        }

        player.GroupLinks.RemoveAll(link => link.CategoryId == categoryId);
        if (player.AssignedCategories.RemoveAll(c => c.Id == categoryId) > 0)
        {
            RefreshPlayerGroups(player);
        }
    }

    private static void RefreshPlayerGroups(Player player)
    {
        SavePrimaryCategory(player);
        ServiceContext.PlayerDataService.RecalculatePlayerRankings();
    }

    private static void SavePrimaryCategory(Player player)
    {
        SetPrimaryCategoryId(player, ServiceContext.CategoryService.GetCategoryRanks());
        ServiceContext.PlayerDataService.UpdatePlayer(player);
    }

    private static int GetPrimaryCategoryId(Player player, IReadOnlyDictionary<int, int> categoryRanks)
    {
        var primaryCategoryId = 0;
        var highestRank = int.MaxValue;

        foreach (var category in player.AssignedCategories)
        {
            if (!categoryRanks.TryGetValue(category.Id, out var rank))
            {
                continue;
            }

            if (rank >= highestRank)
            {
                continue;
            }

            highestRank = rank;
            primaryCategoryId = category.Id;
        }

        return primaryCategoryId;
    }

    #endregion
}
