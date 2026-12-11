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

    public static void Save(HuntTrainRun run, List<Shouter> shouters)
    {
        if (run.MarkCount == 0)
            return;

        var marks = run.FoughtMarks;
        var started = marks.Min(mark => mark.Started);
        var ended = marks.Max(mark => mark.Ended);
        var territoryId = marks[0].TerritoryId;
        var location = Sheets.Locations.GetValueOrDefault(territoryId);
        if (location == null)
            return;

        var riders = Hunters(run).Select(player => ToRider(player, run, location, ended)).ToList();
        AddConductors(riders, shouters, location, ended);
        var train = new HuntTrainRecord(
            territoryId,
            started,
            ended,
            run.YourContentId,
            run.YourJobIds,
            riders.Select(rider => new HuntTrainRider(rider.Player.Id, rider.JobId, rider.Level, started, ended, rider.MarkerIds, rider.InParty)).ToList(),
            marks.Select(mark => new HuntTrainMark(mark.Info.MarkId, mark.TerritoryId, mark.Position.X, mark.Position.Z, mark.Started, mark.Ended)).ToList(),
            run.SessionStarted);

        var encounterId = RepositoryContext.HuntTrainRepository.CreateTrain(train);
        if (encounterId != 0)
            ReplaceVisitMeetings(train);
        Plugin.PluginLog.Information($"[HuntTrain] Saved hunt train {encounterId}: {marks.Count} marks, {riders.Count} riders, {riders.Count(rider => rider.MarkerIds.Count > 0)} conductors.");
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

    private static IEnumerable<PlayerData> Hunters(HuntTrainRun run)
    {
        var needed = System.Math.Min(HunterMarkCount, run.MarkCount);
        return run.SeenRiders.Values.Where(player =>
            player.ContentId != run.YourContentId &&
            run.FoughtMarks.Count(mark => mark.RiderIds.Contains(player.ContentId)) >= needed);
    }

    private static RiderEntry ToRider(PlayerData seen, HuntTrainRun run, LocationData location, long ended)
    {
        var player = ServiceContext.PlayerDataService.GetPlayer(seen.ContentId, seen.Name, seen.HomeWorld) is { } known
            ? SeeAgain(known, seen, location, ended)
            : Create(seen.Name, seen.HomeWorld, seen.ContentId, location, ended, seen);
        EncounterTallyService.RecordEventJob(player, seen.ClassJob, ended);
        ServiceContext.PlayerDataService.UpdatePlayer(player);
        return new RiderEntry(player, seen.ClassJob, seen.Level, [], run.WasInParty(seen.ContentId));
    }

    private static void AddConductors(List<RiderEntry> riders, List<Shouter> shouters, LocationData location, long ended)
    {
        var conductors = shouters.Where(shouter => shouter.Count >= ConductorShoutCount).ToList();
        foreach (var (shouter, index) in conductors.Select((shouter, index) => (shouter, index)))
        {
            var marker = index == 0 ? EncounterMarker.MainConductor : EncounterMarker.Conductor;
            var rider = riders.FirstOrDefault(entry => entry.Player.Name == shouter.Name && entry.Player.WorldId == shouter.WorldId);
            if (rider == null)
            {
                var player = ServiceContext.PlayerDataService.GetPlayer(shouter.Name, shouter.WorldId) is { } known
                    ? SeeAgain(known, null, location, ended)
                    : Create(shouter.Name, shouter.WorldId, 0, location, ended, null);
                ServiceContext.PlayerDataService.UpdatePlayer(player);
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
        var settings = DutySettings.For(location);
        PlayerCategoryService.AssignCategoriesToPlayer(player.Id, settings.DefaultGroupIds.ToList(), settings.DefaultGroupSource);
        return player;
    }
}
