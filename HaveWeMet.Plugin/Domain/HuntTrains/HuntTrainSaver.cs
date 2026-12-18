using System.Collections.Generic;
using System.Linq;
using HaveWeMet.Data;
using HaveWeMet.Infrastructure;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public static class HuntTrainSaver
{
    #region Fields

    private const int HunterMarkCount = 4;
    private const int ConductorShoutCount = 6;

    #endregion

    #region Properties

    private static HuntTracking Tracking => ServiceContext.ConfigService.GetConfig().TrackHunts;

    #endregion

    #region Methods

    public static void SaveTrain(HuntTrainRun run, List<Shouter> shouters)
    {
        var marks = run.FoughtMarks.ToList();
        if (marks.Count > 0 && Tracking is HuntTracking.ATrains or HuntTracking.Both)
        {
            SaveHunt(run, marks, shouters, HuntNames.TrainOf(marks.Select(mark => mark.TerritoryId)));
        }
    }

    public static void SaveSRank(HuntTrainRun run)
    {
        var marks = run.FoughtMarks.ToList();
        if (marks.Count > 0 && Tracking is HuntTracking.SRanks or HuntTracking.Both)
        {
            SaveHunt(run, marks, [], HuntNames.SRankOf(marks.Select(mark => (mark.Info.MarkId, mark.Info.Rank))));
        }
    }

    private static void SaveHunt(HuntTrainRun run, List<HuntMarkFought> marks, List<Shouter> shouters, string label)
    {
        var started = marks.Min(mark => mark.Started);
        var ended = marks.Max(mark => mark.Ended);
        var territoryId = marks[0].TerritoryId;
        var location = Sheets.Locations.GetValueOrDefault(territoryId);
        if (location == null)
        {
            return;
        }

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
            label,
            run.TeleportsTaken.Where(teleport => teleport.Landed < ended).ToList());

        var encounterId = RepositoryContext.HuntTrainRepository.CreateTrain(train);
        if (encounterId != 0)
        {
            OverworldEventPlayers.ReplaceVisitMeetings(train.Marks.Select(mark => mark.TerritoryId).Distinct().ToList(), train.Riders.Select(rider => rider.PlayerId).Distinct().ToList(), train.Started, train.Ended);
        }

        Plugin.PluginLog.Information($"[HuntTrain] Saved {label} {encounterId}: {marks.Count} marks, {train.Teleports.Count(teleport => !teleport.ByGate)} teleports, {riders.Count} riders, {riders.Count(rider => rider.MarkerIds.Count > 0)} conductors.");
    }

    private static IEnumerable<PlayerData> Hunters(HuntTrainRun run, List<HuntMarkFought> marks)
    {
        var needed = marks.All(mark => mark.Info.IsSRankFamily) ? 1 : System.Math.Min(HunterMarkCount, marks.Count);
        var admitted = ServiceContext.ConfigService.GetConfig().HuntEncounters;
        return run.SeenRiders.Values.Where(player =>
            player.ContentId != run.YourContentId &&
            marks.Count(mark => mark.RiderIds.Contains(player.ContentId)) >= needed &&
            OverworldEventPlayers.IsAdmitted(player, run.WasInParty(player.ContentId), admitted));
    }

    private static RiderEntry ToRider(PlayerData seen, HuntTrainRun run, LocationData location, long ended)
    {
        var player = OverworldEventPlayers.SeeOrCreate(seen, location, ended);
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
                    ? OverworldEventPlayers.SeeAgain(known, null, location, ended)
                    : OverworldEventPlayers.Create(shouter.Name, shouter.WorldId, 0, location, ended, null);
                ServiceContext.PlayerDataService.UpdatePlayer(player);
                AddToHuntGroups(player);
                rider = new RiderEntry(player, 0, 0, [], false);
                riders.Add(rider);
            }

            rider.MarkerIds.Add((uint)marker);
        }
    }

    private static void AddToHuntGroups(Player player) =>
        OverworldEventPlayers.AddToGroups(player, ServiceContext.ConfigService.GetConfig().HuntDefaultGroupIds, GroupSource.HuntDefault);

    #endregion

    #region Nested Classes

    private sealed record RiderEntry(Player Player, uint JobId, byte Level, List<uint> MarkerIds, bool InParty);

    #endregion
}
