using System;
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

    private static PluginConfig Config => ServiceContext.ConfigService.GetConfig();
    private static bool SavesTrains => Config.TrackHunts == HuntTracking.ATrains || Config.TrackHunts == HuntTracking.Both;
    private static bool SavesSRanks => Config.TrackHunts == HuntTracking.SRanks || Config.TrackHunts == HuntTracking.Both;

    #endregion

    #region Add

    public static void SaveTrain(HuntTrainRun run, List<Shouter> shouters)
    {
        var marks = run.FoughtMarks.ToList();
        if (marks.Count > 0 && SavesTrains)
        {
            SaveInTurn(run, marks, shouters, HuntNames.TrainOf(marks.Select(m => m.TerritoryId)));
        }
    }

    public static void SaveSRank(HuntTrainRun run)
    {
        var marks = run.FoughtMarks.ToList();
        if (marks.Count > 0 && SavesSRanks)
        {
            SaveInTurn(run, marks, [], HuntNames.SRankOf(marks.Select(m => (m.Info.MarkId, m.Info.Rank))));
        }
    }

    private static void SaveInTurn(HuntTrainRun run, List<HuntMarkFought> marks, List<Shouter> shouters, string label)
    {
        lock (OverworldEventPlayers.SaveTurn)
        {
            SaveHunt(run, marks, shouters, label);
        }
    }

    private static void SaveHunt(HuntTrainRun run, List<HuntMarkFought> marks, List<Shouter> shouters, string label)
    {
        var started = marks.Min(m => m.Started);
        var ended = marks.Max(m => m.Ended);
        var huntTerritory = Sheets.TerritoryLookup.GetValueOrDefault(marks[0].TerritoryId);
        if (huntTerritory == null)
        {
            return;
        }

        var riders = Hunters(run, marks).Select(p => ToRider(p, run, huntTerritory, ended))
                                        .ToList();
        MarkConductors(riders, shouters, run, huntTerritory, ended);
        var savedRiders = riders.Select(r => new HuntTrainRider(r.Player.Id, r.JobId, r.Level, started, ended, r.MarkerIds, r.InParty))
                                .ToList();
        var savedMarks = marks.Select(m => new HuntTrainMark(m.Info.MarkId, m.TerritoryId, m.Position.X, m.Position.Z, m.Started, m.Ended))
                              .ToList();
        var teleports = run.TeleportsTaken.Where(t => t.Landed < ended)
                                          .ToList();
        var train = new HuntTrainRecord(huntTerritory.TerritoryId, started, ended, run.YourContentId, run.YourJobIds, savedRiders, savedMarks, run.SessionStarted, label, teleports);
        var encounterId = RepositoryContext.HuntTrainRepository.CreateTrain(train);
        if (encounterId != 0)
        {
            var territoryIds = marks.Select(m => m.TerritoryId)
                                    .Distinct()
                                    .ToList();
            var playerIds = savedRiders.Select(r => r.PlayerId)
                                       .Distinct()
                                       .ToList();
            OverworldEventPlayers.ReplaceVisitMeetings(territoryIds, playerIds, started, ended);
        }

        Plugin.PluginLog.Debug($"[HuntTrain] Saved {label} {encounterId}: {marks.Count} marks, {teleports.Count(t => !t.ByGate)} teleports, {riders.Count} riders, {riders.Count(r => r.MarkerIds.Count > 0)} conductors.");
    }

    private static void MarkConductors(List<RiderEntry> riders, List<Shouter> shouters, HuntTrainRun run, Territory hunt_territory, long ended)
    {
        var conductors = shouters.Where(s => s.Count >= ConductorShoutCount)
                                 .ToList();
        var marker = conductors.Count == 1 ? EncounterMarker.Conductor : EncounterMarker.CoConductor;
        foreach (var conductor in conductors)
        {
            var rider = riders.FirstOrDefault(r => r.Player.Name == conductor.Name && r.Player.WorldId == conductor.WorldId);
            if (rider == null)
            {
                var seenConductor = run.SeenRiders.Values.FirstOrDefault(r => r.Name == conductor.Name && r.HomeWorld == conductor.WorldId);
                rider = seenConductor == null ? ToRider(conductor, hunt_territory, ended) : ToRider(seenConductor, run, hunt_territory, ended);
                riders.Add(rider);
            }

            rider.MarkerIds.Add((uint)marker);
        }
    }

    private static RiderEntry ToRider(Shouter conductor, Territory hunt_territory, long ended)
    {
        var known = ServiceContext.PlayerDataService.GetPlayer(conductor.Name, conductor.WorldId);
        var conductorPlayer = known == null
            ? OverworldEventPlayers.Create(conductor.Name, conductor.WorldId, 0, hunt_territory, ended, null)
            : OverworldEventPlayers.SeeAgain(known, null, hunt_territory, ended);
        ServiceContext.PlayerDataService.UpdatePlayer(conductorPlayer);
        AddToHuntGroups(conductorPlayer);
        return new RiderEntry(conductorPlayer, 0, 0, [], false);
    }

    private static IEnumerable<PlayerData> Hunters(HuntTrainRun run, List<HuntMarkFought> marks)
    {
        var needed = marks.All(m => m.Info.IsSRankFamily) ? 1 : Math.Min(HunterMarkCount, marks.Count);
        return run.SeenRiders.Values.Where(p => p.ContentId != run.YourContentId &&
                                                marks.Count(m => m.RiderIds.Contains(p.ContentId)) >= needed &&
                                                OverworldEventPlayers.IsAdmitted(p, run.WasInParty(p.ContentId), Config.HuntEncounters));
    }

    private static RiderEntry ToRider(PlayerData seen, HuntTrainRun run, Territory hunt_territory, long ended)
    {
        var ridingPlayer = OverworldEventPlayers.SeeOrCreate(seen, hunt_territory, ended);
        EncounterTallyService.RecordHunt(ridingPlayer, seen.ClassJob, ended);
        AddToHuntGroups(ridingPlayer);
        ServiceContext.PlayerDataService.UpdatePlayer(ridingPlayer);
        return new RiderEntry(ridingPlayer, seen.ClassJob, seen.Level, [], run.WasInParty(seen.ContentId));
    }

    private static void AddToHuntGroups(Player hunter) => OverworldEventPlayers.AddToGroups(hunter, Config.HuntDefaultGroupIds, GroupSource.HuntDefault);

    #endregion

    #region Nested Classes

    private sealed record RiderEntry(Player Player, uint JobId, byte Level, List<uint> MarkerIds, bool InParty);

    #endregion
}
