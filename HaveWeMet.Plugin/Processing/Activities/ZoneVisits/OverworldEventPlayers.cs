using System;
using System.Collections.Generic;
using System.Linq;
using System.Threading;

namespace HaveWeMet;

public static class OverworldEventPlayers
{
    #region Properties

    // Hunts and FATEs are saved in the background, and two at once could both add the same new player or lose a time seen.
    public static Lock SaveTurn { get; } = new();

    #endregion

    #region Update

    public static bool IsAdmitted(PlayerData player, bool was_in_party, ActivityEncounters admitted)
    {
        return admitted switch
        {
            ActivityEncounters.All => true,
            ActivityEncounters.KnownPlayers => was_in_party || ServiceContext.PlayerDataService.GetPlayer(player.ContentId, player.Name, player.HomeWorld) != null,
            ActivityEncounters.Party => was_in_party,
            _ => false,
        };
    }

    public static Player SeeOrCreate(PlayerData seen, Territory event_territory, long ended)
    {
        var known = ServiceContext.PlayerDataService.GetPlayer(seen.ContentId, seen.Name, seen.HomeWorld);
        return known == null ? Create(seen.Name, seen.HomeWorld, seen.ContentId, event_territory, ended, seen) : SeeAgain(known, seen, event_territory, ended);
    }

    public static Player SeeAgain(Player known_player, PlayerData? seen, Territory event_territory, long ended)
    {
        PlayerDataService.CountMeeting(known_player);
        known_player.LastSeen = ended;
        known_player.LastTerritoryType = event_territory.TerritoryId;
        if (known_player.FirstSeen == 0)
        {
            known_player.FirstSeen = ended;
        }

        if (seen != null && known_player.ContentId == 0)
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
            PlayerGroupService.AssignGroupsToPlayer(event_player.Id, group_ids.ToList(), source);
        }
    }

    public static void ReplaceVisitMeetings(List<uint> territory_ids, List<int> player_ids, long started, long ended)
    {
        var meetings = RepositoryContext.HuntTrainRepository.GetVisitMeetingsDuring(territory_ids, player_ids, started, ended);
        if (meetings.Count == 0)
        {
            return;
        }

        var meetingIds = meetings.Select(m => m.Id)
                                 .ToList();
        RepositoryContext.HuntTrainRepository.DeletePlayerEncounters(meetingIds);
        foreach (var playerMeetings in meetings.GroupBy(m => m.PlayerId))
        {
            var metPlayer = ServiceContext.PlayerDataService.GetPlayer(playerMeetings.Key);
            if (metPlayer != null)
            {
                PlayerDataService.CountPasses(metPlayer, -playerMeetings.Count());
                ServiceContext.PlayerDataService.UpdatePlayer(metPlayer);
            }
        }

        EncounterTallyService.Recount(meetings.Select(m => m.PlayerId).Distinct());
        Plugin.PluginLog.Debug($"[Overworld] Replaced {meetings.Count} zone visit meetings with the event they were at.");
    }

    #endregion
}
