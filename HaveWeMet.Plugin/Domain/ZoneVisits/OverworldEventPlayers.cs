using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public static class OverworldEventPlayers
{
    #region Methods

    public static bool IsAdmitted(PlayerData player, bool was_in_party, ActivityEncounters admitted)
    {
        return admitted switch
        {
            ActivityEncounters.All => true,
            ActivityEncounters.KnownPlayers => was_in_party ||
                                               (ServiceContext.PlayerDataService.GetPlayer(player.ContentId, player.Name, player.HomeWorld) != null),
            ActivityEncounters.Party => was_in_party,
            _ => false,
        };
    }

    public static Player SeeOrCreate(PlayerData seen, Territory event_territory, long ended)
    {
        return ServiceContext.PlayerDataService.GetPlayer(seen.ContentId, seen.Name, seen.HomeWorld) is { } known
            ? SeeAgain(known, seen, event_territory, ended)
            : Create(seen.Name, seen.HomeWorld, seen.ContentId, event_territory, ended, seen);
    }

    public static Player SeeAgain(Player known_player, PlayerData? seen, Territory event_territory, long ended)
    {
        known_player.SeenCount += 1;
        known_player.LastSeen = ended;
        known_player.LastTerritoryType = event_territory.TerritoryId;
        if (known_player.FirstSeen == 0)
        {
            known_player.FirstSeen = ended;
        }

        if (seen is { ContentId: not 0 } &&
            known_player.ContentId == 0)
        {
            known_player.ContentId = seen.ContentId;
        }

        return known_player;
    }

    public static Player Create(string player_name, uint world_id, ulong content_id, Territory event_territory, long ended, PlayerData? seen)
    {
        var newPlayer = new Player
        {
            Key = PlayerKeyBuilder.Build(player_name, world_id),
            ContentId = content_id,
            Name = player_name,
            WorldId = world_id,
            Customize = seen?.Customize,
            FreeCompany = FreeCompanyMembership.CheckFreeCompany(seen?.CompanyTag ?? string.Empty, false),
            LastTerritoryType = event_territory.TerritoryId,
            Created = ended,
            FirstSeen = ended,
            LastSeen = ended,
            SeenCount = 1,
        };

        ServiceContext.PlayerDataService.AddPlayer(newPlayer);
        return newPlayer;
    }

    public static void AddToGroups(Player event_player, List<int> group_ids, GroupSource source)
    {
        if (group_ids.Count > 0)
        {
            PlayerCategoryService.AssignCategoriesToPlayer(event_player.Id, group_ids.ToList(), source);
        }
    }

    public static void ReplaceVisitMeetings(List<uint> territory_ids, List<int> player_ids, long started, long ended)
    {
        var meetings = RepositoryContext.HuntTrainRepository.GetVisitMeetingsDuring(territory_ids, player_ids, started, ended);
        if (meetings.Count == 0)
        {
            return;
        }

        RepositoryContext.HuntTrainRepository.DeletePlayerEncounters(meetings.Select(m => m.Id)
                                                                             .ToList());
        foreach (var group in meetings.GroupBy(m => m.PlayerId))
        {
            if (ServiceContext.PlayerDataService.GetPlayer(group.Key) is not { } metPlayer)
            {
                continue;
            }

            metPlayer.OverworldSeenCount = System.Math.Max(0, metPlayer.OverworldSeenCount - group.Count());
            ServiceContext.PlayerDataService.UpdatePlayer(metPlayer);
        }

        Plugin.PluginLog.Information($"[Overworld] Replaced {meetings.Count} zone visit meetings with the event they were at.");
    }

    #endregion
}
