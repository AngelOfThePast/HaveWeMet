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
                                               IsKnown(player),
            ActivityEncounters.Party => was_in_party,
            _ => false,
        };
    }

    private static bool IsKnown(PlayerData player)
    {
        return ServiceContext.PlayerDataService.GetPlayer(player.ContentId, player.Name, player.HomeWorld) != null;
    }

    public static Player SeeOrCreate(PlayerData seen, LocationData location, long ended)
    {
        return ServiceContext.PlayerDataService.GetPlayer(seen.ContentId, seen.Name, seen.HomeWorld) is { } known
            ? SeeAgain(known, seen, location, ended)
            : Create(seen.Name, seen.HomeWorld, seen.ContentId, location, ended, seen);
    }

    public static Player SeeAgain(Player player, PlayerData? seen, LocationData location, long ended)
    {
        player.SeenCount += 1;
        player.LastSeen = ended;
        player.LastTerritoryType = location.TerritoryId;
        if (player.FirstSeen == 0)
        {
            player.FirstSeen = ended;
        }

        if (seen is { ContentId: not 0 } &&
            player.ContentId == 0)
        {
            player.ContentId = seen.ContentId;
        }

        return player;
    }

    public static Player Create(string name, uint world_id, ulong content_id, LocationData location, long ended, PlayerData? seen)
    {
        var player = new Player
        {
            Key = PlayerKeyBuilder.Build(name, world_id),
            ContentId = content_id,
            Name = name,
            WorldId = world_id,
            Customize = seen?.Customize,
            FreeCompany = PlayerFCHelper.CheckFreeCompany(seen?.CompanyTag ?? string.Empty, false),
            LastTerritoryType = location.TerritoryId,
            Created = ended,
            FirstSeen = ended,
            LastSeen = ended,
            SeenCount = 1,
        };

        ServiceContext.PlayerDataService.AddPlayer(player);
        return player;
    }

    public static void AddToGroups(Player player, List<int> group_ids, GroupSource source)
    {
        if (group_ids.Count > 0)
        {
            PlayerCategoryService.AssignCategoriesToPlayer(player.Id, group_ids.ToList(), source);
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
            if (ServiceContext.PlayerDataService.GetPlayer(group.Key) is not { } player)
            {
                continue;
            }

            player.OverworldSeenCount = System.Math.Max(0, player.OverworldSeenCount - group.Count());
            ServiceContext.PlayerDataService.UpdatePlayer(player);
        }

        Plugin.PluginLog.Information($"[Overworld] Replaced {meetings.Count} zone visit meetings with the event they were at.");
    }

    #endregion
}
