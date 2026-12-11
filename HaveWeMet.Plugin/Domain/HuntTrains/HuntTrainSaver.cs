using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Data;
using HaveWeMet.Domain.Common;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public static class HuntTrainSaver
{
    private const int HunterMarkCount = 4;
    private const int ConductorShoutCount = 6;

    private sealed record RiderEntry(Player Player, uint JobId, byte Level, List<uint> MarkerIds, bool InParty);

    public static void SaveTrain(HuntTrainRun run, List<Shouter> shouters)
    {
        var marks = run.FoughtMarks.ToList();
        if (marks.Count > 0 && Tracking is HuntTracking.ATrains or HuntTracking.Both)
            SaveHunt(run, marks, shouters, HuntNames.TrainOf(marks.Select(mark => mark.TerritoryId)));
    }

    public static void SaveSRank(HuntTrainRun run)
    {
        var marks = run.FoughtMarks.ToList();
        if (marks.Count > 0 && Tracking is HuntTracking.SRanks or HuntTracking.Both)
            SaveHunt(run, marks, [], HuntNames.SRankOf(marks.Select(mark => (mark.Info.MarkId, mark.Info.Rank))));
    }

    private static HuntTracking Tracking => ServiceContext.ConfigService.GetConfig().TrackHunts;

    private static void SaveHunt(HuntTrainRun run, List<HuntMarkFought> marks, List<Shouter> shouters, string label)
    {
        var started = marks.Min(mark => mark.Started);
        var ended = marks.Max(mark => mark.Ended);
        var territoryId = marks[0].TerritoryId;
        var location = Sheets.Locations.GetValueOrDefault(territoryId);
        if (location == null)
            return;

        var riders = Hunters(run, marks).Select(player => ToRider(player, run, location, ended)).ToList();
        AddConductors(riders, shouters, run, location, ended);
        var train = new HuntTrainRecord(
            territoryId,
            started,
            ended,
            run.YourContentId,
            run.YourJobIds,
            riders.Select(rider => new HuntTrainRider(rider.Player.Id, rider.JobId, rider.Level, started, ended, rider.MarkerIds, rider.InParty)).ToList(),
            marks.Select(mark => new HuntTrainMark(mark.Info.MarkId, mark.TerritoryId, mark.Position.X, mark.Position.Z, mark.Started, mark.Ended)).ToList(),
            run.SessionStarted,
            label);

        var encounterId = RepositoryContext.HuntTrainRepository.CreateTrain(train);
        if (encounterId != 0)
            ReplaceVisitMeetings(train);
        Plugin.PluginLog.Information($"[HuntTrain] Saved {label} {encounterId}: {marks.Count} marks, {riders.Count} riders, {riders.Count(rider => rider.MarkerIds.Count > 0)} conductors.");
    }

    private static void ReplaceVisitMeetings(HuntTrainRecord train)
    {
        var territoryIds = train.Marks.Select(mark => mark.TerritoryId).Distinct().ToList();
        var playerIds = train.Riders.Select(rider => rider.PlayerId).Distinct().ToList();
        var meetings = RepositoryContext.HuntTrainRepository.GetVisitMeetingsDuring(territoryIds, playerIds, train.Started, train.Ended);
        if (meetings.Count == 0)
            return;

        RepositoryContext.HuntTrainRepository.DeletePlayerEncounters(meetings.Select(meeting => meeting.Id).ToList());
        foreach (var group in meetings.GroupBy(meeting => meeting.PlayerId))
        {
            if (ServiceContext.PlayerDataService.GetPlayer(group.Key) is not { } player)
                continue;

            player.OverworldSeenCount = System.Math.Max(0, player.OverworldSeenCount - group.Count());
            ServiceContext.PlayerDataService.UpdatePlayer(player);
        }

        Plugin.PluginLog.Information($"[HuntTrain] Replaced {meetings.Count} zone visit meetings with the train.");
    }

    private static IEnumerable<PlayerData> Hunters(HuntTrainRun run, List<HuntMarkFought> marks)
    {
        var needed = marks.All(mark => mark.Info.IsSRankFamily) ? 1 : System.Math.Min(HunterMarkCount, marks.Count);
        var admitted = ServiceContext.ConfigService.GetConfig().HuntEncounters;
        return run.SeenRiders.Values.Where(player =>
            player.ContentId != run.YourContentId &&
            marks.Count(mark => mark.RiderIds.Contains(player.ContentId)) >= needed &&
            IsAdmitted(player, run, admitted));
    }

    private static bool IsAdmitted(PlayerData player, HuntTrainRun run, ActivityEncounters admitted) => admitted switch
    {
        ActivityEncounters.All => true,
        ActivityEncounters.KnownPlayers => run.WasInParty(player.ContentId) || IsKnown(player),
        ActivityEncounters.Party => run.WasInParty(player.ContentId),
        _ => false,
    };

    private static bool IsKnown(PlayerData player) =>
        ServiceContext.PlayerDataService.GetPlayer(player.ContentId, player.Name, player.HomeWorld) is { } known && TimesSeen.HasMet(known);

    private static RiderEntry ToRider(PlayerData seen, HuntTrainRun run, LocationData location, long ended)
    {
        var player = ServiceContext.PlayerDataService.GetPlayer(seen.ContentId, seen.Name, seen.HomeWorld) is { } known
            ? SeeAgain(known, seen, location, ended)
            : Create(seen.Name, seen.HomeWorld, seen.ContentId, location, ended, seen);
        EncounterTallyService.RecordHunt(player, seen.ClassJob, ended);
        AddToHuntGroups(player);
        ServiceContext.PlayerDataService.UpdatePlayer(player);
        return new RiderEntry(player, seen.ClassJob, seen.Level, [], run.WasInParty(seen.ContentId));
    }

    private static void AddConductors(List<RiderEntry> riders, List<Shouter> shouters, HuntTrainRun run, LocationData location, long ended)
    {
        var conductors = shouters.Where(shouter => shouter.Count >= ConductorShoutCount).ToList();
        var marker = conductors.Count == 1 ? EncounterMarker.Conductor : EncounterMarker.CoConductor;
        foreach (var shouter in conductors)
        {
            var rider = riders.FirstOrDefault(entry => entry.Player.Name == shouter.Name && entry.Player.WorldId == shouter.WorldId);
            if (rider == null && run.SeenRiders.Values.FirstOrDefault(seen => seen.Name == shouter.Name && seen.HomeWorld == shouter.WorldId) is { } seenConductor)
            {
                rider = ToRider(seenConductor, run, location, ended);
                riders.Add(rider);
            }

            if (rider == null)
            {
                var player = ServiceContext.PlayerDataService.GetPlayer(shouter.Name, shouter.WorldId) is { } known
                    ? SeeAgain(known, null, location, ended)
                    : Create(shouter.Name, shouter.WorldId, 0, location, ended, null);
                ServiceContext.PlayerDataService.UpdatePlayer(player);
                AddToHuntGroups(player);
                rider = new RiderEntry(player, 0, 0, [], false);
                riders.Add(rider);
            }

            rider.MarkerIds.Add((uint)marker);
        }
    }

    private static Player SeeAgain(Player player, PlayerData? seen, LocationData location, long ended)
    {
        player.SeenCount += 1;
        player.LastSeen = ended;
        player.LastTerritoryType = location.TerritoryId;
        if (player.FirstSeen == 0)
            player.FirstSeen = ended;
        if (seen is { ContentId: not 0 } && player.ContentId == 0)
            player.ContentId = seen.ContentId;

        return player;
    }

    private static Player Create(string name, uint worldId, ulong contentId, LocationData location, long ended, PlayerData? seen)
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

    private static void AddToHuntGroups(Player player)
    {
        var groupIds = ServiceContext.ConfigService.GetConfig().HuntDefaultGroupIds;
        if (groupIds.Count > 0)
            PlayerCategoryService.AssignCategoriesToPlayer(player.Id, groupIds.ToList(), GroupSource.HuntDefault);
    }
}
