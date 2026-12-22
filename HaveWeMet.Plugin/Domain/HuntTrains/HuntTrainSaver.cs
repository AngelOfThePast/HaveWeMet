using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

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
            SaveHunt(run, marks, shouters, HuntNames.TrainOf(marks.Select(m => m.TerritoryId)));
        }
    }

    public static void SaveSRank(HuntTrainRun run)
    {
        var marks = run.FoughtMarks.ToList();
        if (marks.Count > 0 && Tracking is HuntTracking.SRanks or HuntTracking.Both)
        {
            SaveHunt(run, marks, [], HuntNames.SRankOf(marks.Select(m => (m.Info.MarkId, m.Info.Rank))));
        }
    }

    private static void SaveHunt(HuntTrainRun run, List<HuntMarkFought> marks, List<Shouter> shouters, string label)
    {
        var started = marks.Min(m => m.Started);
        var ended = marks.Max(m => m.Ended);
        var territoryId = marks[0].TerritoryId;
        var huntTerritory = Sheets.TerritoryLookup.GetValueOrDefault(territoryId);
        if (huntTerritory == null)
        {
            return;
        }

        var riders = Hunters(run, marks).Select(p => ToRider(p, run, huntTerritory, ended))
                                        .ToList();

        var conductors = shouters.Where(s => s.Count >= ConductorShoutCount)
                                 .ToList();
        var marker = conductors.Count == 1 ? EncounterMarker.Conductor : EncounterMarker.CoConductor;
        foreach (var conductor in conductors)
        {
            var rider = riders.FirstOrDefault(e => e.Player.Name == conductor.Name &&
                                                   e.Player.WorldId == conductor.WorldId);
            if (rider == null &&
                run.SeenRiders.Values.FirstOrDefault(s => s.Name == conductor.Name &&
                                                          s.HomeWorld == conductor.WorldId) is { } seenConductor)
            {
                rider = ToRider(seenConductor, run, huntTerritory, ended);
                riders.Add(rider);
            }

            if (rider == null)
            {
                var conductorPlayer = ServiceContext.PlayerDataService.GetPlayer(conductor.Name, conductor.WorldId) is { } known
                    ? OverworldEventPlayers.SeeAgain(known, null, huntTerritory, ended)
                    : OverworldEventPlayers.Create(conductor.Name, conductor.WorldId, 0, huntTerritory, ended, null);
                ServiceContext.PlayerDataService.UpdatePlayer(conductorPlayer);
                AddToHuntGroups(conductorPlayer);
                rider = new RiderEntry(conductorPlayer, 0, 0, [], false);
                riders.Add(rider);
            }

            rider.MarkerIds.Add((uint)marker);
        }

        var train = new HuntTrainRecord(
            territoryId,
            started,
            ended,
            run.YourContentId,
            run.YourJobIds,
            riders.Select(r => new HuntTrainRider(r.Player.Id, r.JobId, r.Level, started, ended, r.MarkerIds, r.InParty))
                  .ToList(),
            marks.Select(m => new HuntTrainMark(m.Info.MarkId, m.TerritoryId, m.Position.X, m.Position.Z, m.Started, m.Ended))
                 .ToList(),
            run.SessionStarted,
            label,
            run.TeleportsTaken.Where(t => t.Landed < ended)
                              .ToList());

        var encounterId = RepositoryContext.HuntTrainRepository.CreateTrain(train);
        if (encounterId != 0)
        {
            OverworldEventPlayers.ReplaceVisitMeetings(train.Marks.Select(m => m.TerritoryId)
                                                                  .Distinct()
                                                                  .ToList(), train.Riders.Select(r => r.PlayerId)
                                                                                         .Distinct()
                                                                                         .ToList(), train.Started, train.Ended);
        }

        Plugin.PluginLog.Information($"[HuntTrain] Saved {label} {encounterId}: {marks.Count} marks, {train.Teleports.Count(t => !t.ByGate)} teleports, {riders.Count} riders, {riders.Count(r => r.MarkerIds.Count > 0)} conductors.");
    }

    private static IEnumerable<PlayerData> Hunters(HuntTrainRun run, List<HuntMarkFought> marks)
    {
        var needed = marks.All(m => m.Info.IsSRankFamily) ? 1 : System.Math.Min(HunterMarkCount, marks.Count);
        var admitted = ServiceContext.ConfigService.GetConfig().HuntEncounters;
        return run.SeenRiders.Values.Where(p =>
            p.ContentId != run.YourContentId &&
            marks.Count(m => m.RiderIds.Contains(p.ContentId)) >= needed &&
            OverworldEventPlayers.IsAdmitted(p, run.WasInParty(p.ContentId), admitted));
    }

    private static RiderEntry ToRider(PlayerData seen, HuntTrainRun run, Territory hunt_territory, long ended)
    {
        var ridingPlayer = OverworldEventPlayers.SeeOrCreate(seen, hunt_territory, ended);
        EncounterTallyService.RecordHunt(ridingPlayer, seen.ClassJob, ended);
        AddToHuntGroups(ridingPlayer);
        ServiceContext.PlayerDataService.UpdatePlayer(ridingPlayer);
        return new RiderEntry(ridingPlayer, seen.ClassJob, seen.Level, [], run.WasInParty(seen.ContentId));
    }

    private static void AddToHuntGroups(Player hunter)
    {
        OverworldEventPlayers.AddToGroups(hunter, ServiceContext.ConfigService.GetConfig().HuntDefaultGroupIds, GroupSource.HuntDefault);
    }

    #endregion

    #region Nested Classes

    private sealed record RiderEntry(Player Player, uint JobId, byte Level, List<uint> MarkerIds, bool InParty);

    #endregion
}
