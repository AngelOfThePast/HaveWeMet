using System.Collections.Generic;
using System.Linq;
using System;
using System.Threading.Tasks;

namespace HaveWeMet;

public class PlayerDataService
{
    #region Fields

    private const int MaxBatchSize = 500;

    #endregion

    #region Events

    public event Action<Player>? PlayerUpdated;

    #endregion

    #region Get

    public IEnumerable<Player> GetAllPlayers() => ServiceContext.PlayerCacheService.GetPlayers();

    public Player? GetPlayer(int player_id) => ServiceContext.PlayerCacheService.GetPlayer(player_id);

    public Player? GetPlayer(ulong content_id)
    {
        return content_id == 0 ? null : ServiceContext.PlayerCacheService.GetPlayer(content_id);
    }

    public Player? GetPlayer(uint entity_id) => ServiceContext.PlayerCacheService.GetPlayer(entity_id);

    public Player? GetPlayer(string player_name, uint world_id)
    {
        return ServiceContext.PlayerCacheService.GetPlayers(player_name, world_id).MaxBy(p => p.Created);
    }

    public Player? GetPlayer(ulong content_id, string player_name, uint world_id)
    {
        var playerWithContentId = this.GetPlayer(content_id);
        if (playerWithContentId != null)
        {
            return playerWithContentId;
        }

        var playerWithName = this.GetPlayer(player_name, world_id);
        return content_id == 0 || playerWithName?.ContentId == 0 ? playerWithName : null;
    }

    #endregion

    #region Add

    public void AddPlayer(Player new_player)
    {
        new_player.Id = RepositoryContext.PlayerRepository.CreatePlayer(new_player, new_player.ContentId);
        new_player.PlayerConfig.PlayerId = new_player.Id;
        ServiceContext.PlayerCacheService.AddPlayer(new_player);
        if (new_player.PrimaryGroupId != 0)
        {
            PlayerGroupService.AssignGroupToPlayer(new_player.Id, new_player.PrimaryGroupId, GroupSource.Manual);
        }
    }

    #endregion

    #region Update

    public void RefreshAllPlayers() => Task.Run(ServiceContext.PlayerCacheService.LoadPlayers);

    public void RecalculatePlayerRankings() => Task.Run(() => SafeAction.Run(ServiceContext.PlayerCacheService.Resort, "Failed to resort the player list."));

    public void UpdatePlayerNotes(int player_id, string notes)
    {
        var changedPlayer = this.GetPlayer(player_id);
        if (changedPlayer != null)
        {
            changedPlayer.Notes = notes;
            RepositoryContext.PlayerRepository.UpdatePlayer(changedPlayer);
            ServiceContext.PlayerCacheService.UpdatePlayer(changedPlayer);
        }
    }

    public void UpdatePlayer(Player changed_player)
    {
        ServiceContext.PlayerCacheService.UpdatePlayer(changed_player);
        RepositoryContext.PlayerRepository.UpdatePlayer(changed_player);
        this.PlayerUpdated?.Invoke(changed_player);
    }

    #endregion

    #region Delete

    public void DeletePlayer(int player_id)
    {
        PlayerHistoryService.DeleteCustomizeHistory(player_id);
        PlayerHistoryService.DeleteNameWorldHistory(player_id);
        PlayerGroupService.DeletePlayerGroupsByPlayerId(player_id);
        RepositoryContext.PlayerConfigRepository.DeletePlayerConfigByPlayerId(player_id);
        PlayerTagService.DeletePlayerTagsByPlayerId(player_id);
        PlayerEncounterService.DeletePlayerEncountersByPlayer(player_id);
        RepositoryContext.PlayerRepository.DeletePlayer(player_id);
        ServiceContext.PlayerCacheService.RemovePlayer(player_id);
    }

    public void ClearGroupFromPlayers(int group_id) => ServiceContext.PlayerCacheService.RemoveGroup(group_id);

    public void DeletePlayers(IReadOnlyCollection<int> group_ids)
    {
        var playerIds = ServiceContext.PlayerCacheService.GetPlayersForDeletion(group_ids).Select(p => p.Id);
        foreach (var batch in playerIds.Chunk(MaxBatchSize))
        {
            RepositoryContext.PlayerRepository.DeletePlayersWithRelations(batch.ToList());
        }

        RepositoryContext.RunMaintenanceChecks(true);
        this.RefreshAllPlayers();
    }

    public void DeletePlayerConfigs(IReadOnlyCollection<int> group_ids)
    {
        var playerConfigIds = ServiceContext.PlayerCacheService.GetPlayerConfigsForDeletion(group_ids).Select(c => c.Id);
        foreach (var batch in playerConfigIds.Chunk(MaxBatchSize))
        {
            RepositoryContext.PlayerConfigRepository.DeletePlayerConfigs(batch.ToList());
        }

        RepositoryContext.RunMaintenanceChecks(true);
        this.RefreshAllPlayers();
    }

    public void DeleteHistory(int player_id)
    {
        PlayerHistoryService.DeleteCustomizeHistory(player_id);
        PlayerHistoryService.DeleteNameWorldHistory(player_id);
        this.RefreshAllPlayers();
    }

    #endregion
}
