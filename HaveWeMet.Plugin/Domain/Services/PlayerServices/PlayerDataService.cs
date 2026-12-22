using System.Collections;
using System.Collections.Generic;
using System.Linq;
using System;
using System.Threading.Tasks;

namespace HaveWeMet;

public class PlayerDataService
{
    #region Fields

    public Action<Player>? PlayerUpdated;
    private const int MaxBatchSize = 500;

    #endregion

    #region Methods

    public IEnumerable<Player> GetAllPlayers()
    {
        return ServiceContext.PlayerCacheService.GetPlayers();
    }

    public Player? GetPlayer(int player_id)
    {
        return ServiceContext.PlayerCacheService.GetPlayer(player_id);
    }

    public Player? GetPlayer(ulong content_id)
    {
        return content_id == 0 ? null : ServiceContext.PlayerCacheService.GetPlayer(content_id);
    }

    public Player? GetPlayer(uint entity_id)
    {
        return ServiceContext.PlayerCacheService.GetPlayer(entity_id);
    }

    public Player? GetPlayer(string player_name, uint world_id)
    {
        var players = ServiceContext.PlayerCacheService.GetPlayers(player_name, world_id);
        return players.Count switch
        {
            0 => null,
            1 => players.First(),
            _ => players.OrderByDescending(p => p.Created)
                        .First()
        };
    }

    public Player? GetPlayer(ulong content_id, string player_name, uint world_id)
    {
        if (content_id != 0)
        {
            var playerFromContentId = this.GetPlayer(content_id);
            if (playerFromContentId != null)
            {
                return playerFromContentId;
            }

            var playerFromNameWorldId = this.GetPlayer(player_name, world_id);
            return playerFromNameWorldId?.ContentId == 0 ? playerFromNameWorldId : null;
        }

        return this.GetPlayer(player_name, world_id);
    }

    public void DeletePlayer(int player_id)
    {
        Plugin.PluginLog.Verbose($"PlayerDataService.DeletePlayer(): {player_id}");
        PlayerHistoryService.DeleteCustomizeHistory(player_id);
        PlayerHistoryService.DeleteNameWorldHistory(player_id);
        PlayerCategoryService.DeletePlayerCategoryByPlayerId(player_id);
        PlayerConfigService.DeletePlayerConfig(player_id);
        PlayerTagService.DeletePlayerTagsByPlayerId(player_id);
        PlayerEncounterService.DeletePlayerEncountersByPlayer(player_id);
        RepositoryContext.PlayerRepository.DeletePlayer(player_id);
        ServiceContext.PlayerCacheService.RemovePlayer(player_id);
    }

    public void UpdatePlayer(Player changed_player)
    {
        Plugin.PluginLog.Verbose($"PlayerDataService.UpdatePlayer(): {changed_player.Id}");
        ServiceContext.PlayerCacheService.UpdatePlayer(changed_player);
        RepositoryContext.PlayerRepository.UpdatePlayer(changed_player);
        this.PlayerUpdated?.Invoke(changed_player);
    }

    public void AddPlayer(Player new_player)
    {
        Plugin.PluginLog.Verbose($"PlayerDataService.AddPlayer(): {new_player.Id}");
        new_player.Id = RepositoryContext.PlayerRepository.CreatePlayer(new_player, new_player.ContentId);
        new_player.PlayerConfig.PlayerId = new_player.Id;
        ServiceContext.PlayerCacheService.AddPlayer(new_player);
        if (new_player.PrimaryCategoryId != 0)
        {
            PlayerCategoryService.AssignCategoryToPlayer(new_player.Id, new_player.PrimaryCategoryId, GroupSource.Manual);
        }
        else
        {
            Plugin.PluginLog.Verbose($"PlayerDataService.AddPlayer(): No category assigned to player: {new_player.Id}");
        }
    }

    public void ClearCategoryFromPlayers(int category_id)
    {
        ServiceContext.PlayerCacheService.RemoveCategory(category_id);
    }

    public void RefreshAllPlayers()
    {
        Plugin.PluginLog.Verbose("PlayerDataService.RefreshAllPlayers()");
        Task.Run(ServiceContext.PlayerCacheService.LoadPlayers);
    }

    public void RecalculatePlayerRankings()
    {
        Plugin.PluginLog.Verbose($"PlayerDataService.RecalculatePlayerRankings()");
        Task.Run(() =>
        {
            try
            {
                ServiceContext.PlayerCacheService.Resort();
            }
            catch (Exception ex)
            {
                Plugin.PluginLog.Verbose(ex, "PlayerDataService.RecalculatePlayerRankings()");
            }
        });
    }

    public void DeletePlayers(IReadOnlyCollection<int> group_ids)
    {
        var playerIds = ServiceContext.PlayerCacheService.GetPlayersForDeletion(group_ids).Select(p => p.Id)
                                                                                          .ToList();

        for (var i = 0; i < playerIds.Count; i += MaxBatchSize)
        {
            RepositoryContext.PlayerRepository.DeletePlayersWithRelations(playerIds.Skip(i)
                                                                                   .Take(MaxBatchSize)
                                                                                   .ToList());
        }

        RepositoryContext.RunMaintenanceChecks(true);
        this.RefreshAllPlayers();
    }

    public void DeletePlayerConfigs(IReadOnlyCollection<int> group_ids)
    {
        var playerConfigIds = ServiceContext.PlayerCacheService.GetPlayerConfigsForDeletion(group_ids).Select(p => p.Id)
                                                                                                      .ToList();

        for (var i = 0; i < playerConfigIds.Count; i += MaxBatchSize)
        {
            RepositoryContext.PlayerConfigRepository.DeletePlayerConfigs(playerConfigIds.Skip(i)
                                                                                        .Take(MaxBatchSize)
                                                                                        .ToList());
        }

        RepositoryContext.RunMaintenanceChecks(true);
        this.RefreshAllPlayers();
    }

    public void UpdatePlayerNotes(int player_id, string notes)
    {
        Plugin.PluginLog.Verbose($"PlayerDataService.UpdatePlayerNotes(): {player_id}");
        var changedPlayer = ServiceContext.PlayerCacheService.GetPlayer(player_id);
        if (changedPlayer == null)
        {
            return;
        }

        changedPlayer.Notes = notes;
        RepositoryContext.PlayerRepository.UpdatePlayer(changedPlayer);
        ServiceContext.PlayerCacheService.UpdatePlayer(changedPlayer);
    }

    public void DeleteHistory(int player_id)
    {
        PlayerHistoryService.DeleteCustomizeHistory(player_id);
        PlayerHistoryService.DeleteNameWorldHistory(player_id);
        this.RefreshAllPlayers();
    }

    #endregion
}
