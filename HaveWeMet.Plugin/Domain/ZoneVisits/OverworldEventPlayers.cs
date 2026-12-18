using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Data;
using HaveWeMet.Domain.Common;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public static class OverworldEventPlayers
{
    #region Methods

    public static bool IsAdmitted(PlayerData player, bool wasInParty, ActivityEncounters admitted) => admitted switch
    {
        ActivityEncounters.All => true,
        ActivityEncounters.KnownPlayers => wasInParty || IsKnown(player),
        ActivityEncounters.Party => wasInParty,
        _ => false,
    };

    private static bool IsKnown(PlayerData player) =>
        ServiceContext.PlayerDataService.GetPlayer(player.ContentId, player.Name, player.HomeWorld) != null;

    public static Player SeeOrCreate(PlayerData seen, LocationData location, long ended) =>
        ServiceContext.PlayerDataService.GetPlayer(seen.ContentId, seen.Name, seen.HomeWorld) is { } known
            ? SeeAgain(known, seen, location, ended)
            : Create(seen.Name, seen.HomeWorld, seen.ContentId, location, ended, seen);

    public static Player SeeAgain(Player player, PlayerData? seen, LocationData location, long ended)
    {
        player.SeenCount += 1;
        player.LastSeen = ended;
        player.LastTerritoryType = location.TerritoryId;
        if (player.FirstSeen == 0)
        {
            player.FirstSeen = ended;
        }

        if (seen is { ContentId: not 0 } && player.ContentId == 0)
        {
            player.ContentId = seen.ContentId;
        }

        return player;
    }

    public static Player Create(string name, uint worldId, ulong contentId, LocationData location, long ended, PlayerData? seen)
    {
        var player = new Player
        {
            Key = PlayerKeyBuilder.Build(name, worldId),
            ContentId = contentId,
            Name = name,
            WorldId = worldId,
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

    public static void AddToGroups(Player player, List<int> groupIds, GroupSource source)
    {
        if (groupIds.Count > 0)
        {
            PlayerCategoryService.AssignCategoriesToPlayer(player.Id, groupIds.ToList(), source);
        }
    }

    public static void ReplaceVisitMeetings(List<uint> territoryIds, List<int> playerIds, long started, long ended)
    {
        var meetings = RepositoryContext.HuntTrainRepository.GetVisitMeetingsDuring(territoryIds, playerIds, started, ended);
        if (meetings.Count == 0)
        {
            return;
        }

        RepositoryContext.HuntTrainRepository.DeletePlayerEncounters(meetings.Select(meeting => meeting.Id).ToList());
        foreach (var group in meetings.GroupBy(meeting => meeting.PlayerId))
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
