using System.Collections.Generic;
using System.Linq;
using System.Threading.Tasks;

namespace HaveWeMet;

public class PlayerCategoryService
{
    #region Methods

    public static void AssignCategoriesToPlayers(IReadOnlyCollection<Player> players, IReadOnlyCollection<GroupAssignment> assignments)
    {
        Task.Run(() =>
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
    }

    public static void AssignCategoryToPlayer(int player_id, int category_id, GroupSource source)
    {
        Task.Run(() => AssignCategoriesToPlayerSync(player_id, [category_id], source));
    }

    public static void AssignCategoriesToPlayer(int player_id, IReadOnlyCollection<int> category_ids, GroupSource source)
    {
        Task.Run(() => AssignCategoriesToPlayerSync(player_id, category_ids, source));
    }

    public static int CountPlayersAddedBy(int category_id, GroupSource source)
    {
        return RepositoryContext.PlayerCategoryRepository.GetPlayerIdsAddedBy(category_id, source).Count;
    }

    public static void RemoveSourceFromAllPlayers(int category_id, GroupSource source)
    {
        Task.Run(() =>
    {
        Plugin.PluginLog.Verbose($"Entering PlayerCategoryService.RemoveSourceFromAllPlayers(): {category_id}, {source}");
        foreach (var playerId in RepositoryContext.PlayerCategoryRepository.GetPlayerIdsAddedBy(category_id, source))
        {
            RemoveSourceFromPlayerSync(playerId, category_id, source);
        }
    });
    }

    public static void RemoveSourceFromPlayer(int player_id, int category_id, GroupSource source)
    {
        Task.Run(() => RemoveSourceFromPlayerSync(player_id, category_id, source));
    }

    public static void RemovePlayerAddedGroups(int player_id)
    {
        Task.Run(() =>
    {
        Plugin.PluginLog.Verbose($"Entering PlayerCategoryService.RemovePlayerAddedGroups(): {player_id}");
        var player = ServiceContext.PlayerDataService.GetPlayer(player_id);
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
            RemoveSourceFromPlayerSync(player_id, categoryId, GroupSource.Manual);
        }
    });
    }

    public static void ConvertSourceToManual(int category_id, GroupSource source)
    {
        Task.Run(() =>
    {
        Plugin.PluginLog.Verbose($"Entering PlayerCategoryService.ConvertSourceToManual(): {category_id}, {source}");
        var affectedPlayerIds = RepositoryContext.PlayerCategoryRepository.GetPlayerIdsAddedBy(category_id, source);
        RepositoryContext.PlayerCategoryRepository.ConvertSourceToManual(category_id, source);

        var convertedLink = new GroupAssignment(category_id, source);
        var playerAddedLink = new GroupAssignment(category_id, GroupSource.Manual);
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

    public static void DeletePlayerCategoryByCategoryId(int category_id)
    {
        RepositoryContext.PlayerCategoryRepository.DeletePlayerCategoryByCategoryId(category_id);
    }

    public static void DeletePlayerCategoryByPlayerId(int player_id)
    {
        RepositoryContext.PlayerCategoryRepository.DeletePlayerCategoryByPlayerId(player_id);
    }

    public static void SetPrimaryCategoryId(Player player, Dictionary<int, int> category_ranks)
    {
        player.PrimaryCategoryId = GetPrimaryCategoryId(player, category_ranks);
    }

    private static void AssignCategoriesToPlayerSync(int player_id, IReadOnlyCollection<int> category_ids, GroupSource source)
    {
        var joinedAnyGroup = false;
        foreach (var categoryId in category_ids)
        {
            joinedAnyGroup |= TryAddToGroup(player_id, categoryId, source);
        }

        if (joinedAnyGroup)
        {
            ServiceContext.PlayerDataService.RecalculatePlayerRankings();
        }
    }

    private static bool TryAddToGroup(int player_id, int category_id, GroupSource source)
    {
        Plugin.PluginLog.Verbose($"Entering PlayerCategoryService.TryAddToGroup(): {player_id}, {category_id}, {source}");
        var category = ServiceContext.CategoryService.GetCategoryById(category_id);
        if (category == null)
        {
            Plugin.PluginLog.Warning($"Category not found, categoryId: {category_id}");
            return false;
        }

        var player = ServiceContext.PlayerDataService.GetPlayer(player_id);
        if (player == null)
        {
            Plugin.PluginLog.Warning($"Player not found, playerId: {player_id}");
            return false;
        }

        RepositoryContext.PlayerCategoryRepository.AddSource(player_id, category_id, source);
        var link = new GroupAssignment(category_id, source);
        var isNewLink = !player.GroupLinks.Contains(link);
        if (isNewLink)
        {
            player.GroupLinks.Add(link);
        }

        if (player.AssignedCategories.Any(c => c.Id == category_id))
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

    private static void RemoveSourceFromPlayerSync(int player_id, int category_id, GroupSource source)
    {
        var stillInGroup = RepositoryContext.PlayerCategoryRepository.RemoveSourceAndCheckMembership(player_id, category_id, source);
        var player = ServiceContext.PlayerDataService.GetPlayer(player_id);
        if (player == null)
        {
            Plugin.PluginLog.Warning($"Player not found, playerId: {player_id}");
            return;
        }

        player.GroupLinks.Remove(new GroupAssignment(category_id, source));
        if (stillInGroup)
        {
            ServiceContext.PlayerDataService.UpdatePlayer(player);
            return;
        }

        player.GroupLinks.RemoveAll(link => link.CategoryId == category_id);
        if (player.AssignedCategories.RemoveAll(c => c.Id == category_id) > 0)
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

    private static int GetPrimaryCategoryId(Player player, IReadOnlyDictionary<int, int> category_ranks)
    {
        var primaryCategoryId = 0;
        var highestRank = int.MaxValue;

        foreach (var category in player.AssignedCategories)
        {
            if (!category_ranks.TryGetValue(category.Id, out var rank))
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
