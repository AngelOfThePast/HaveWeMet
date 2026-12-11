using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;
using HaveWeMet.Data;

namespace HaveWeMet.Domain;

public class HuntTrainService
{
    private const float RiderRadius = 50f;
    private const long QuietEndMilliseconds = 480000;
    private const long CityEndMilliseconds = 180000;
    private const long ShoutLeadMilliseconds = 480000;
    private const int TyftsToEnd = 5;

    private sealed class MarkInProgress(HuntMarkInfo info, uint territoryId, Vector3 position, long started)
    {
        public HuntMarkInfo Info { get; } = info;
        public uint TerritoryId { get; } = territoryId;
        public Vector3 Position { get; set; } = position;
        public long Started { get; } = started;
        public HashSet<ulong> RiderIds { get; } = [];
    }

    private readonly Dictionary<ulong, MarkInProgress> ActiveMarks = [];
    private readonly object Lock = new();
    private HuntTrainRun? Run;

    public void Dispose() => End("the plugin unloading", waitForSave: true);

    public void LoggedOut() => End("logging out");

    public void Update(HuntFrame? frame, List<PlayerData> objectPlayers, HashSet<ulong> partyIds, ulong yourContentId)
    {
        if (frame == null)
        {
            End("hunt train tracking being turned off");
            return;
        }

        lock (Lock)
        {
            var now = Now();
            WatchMarks(frame, objectPlayers, now);
            if (Run is not { } run)
                return;

            run.Note(frame, partyIds, yourContentId, now);
            if (EndReason(run, frame, now) is { } reason)
                EndLocked(reason, waitForSave: false);
        }
    }

    private void WatchMarks(HuntFrame frame, List<PlayerData> objectPlayers, long now)
    {
        var seenIds = new HashSet<ulong>();
        foreach (var mark in frame.Marks)
        {
            seenIds.Add(mark.ObjectId);
            if (!ActiveMarks.TryGetValue(mark.ObjectId, out var inProgress))
            {
                if (!mark.IsEngaged || mark.IsDead)
                    continue;

                inProgress = StartMark(mark, frame.TerritoryId, now);
            }

            inProgress.Position = mark.Position;
            inProgress.RiderIds.UnionWith(RidersAround(mark.Position, objectPlayers));
            Run!.SeeRiders(objectPlayers, inProgress.RiderIds);
            if (mark.IsDead)
                FinishMark(mark.ObjectId, now);
        }

        foreach (var goneId in ActiveMarks.Keys.Where(id => !seenIds.Contains(id)).ToList())
            FinishMark(goneId, now);
    }

    private MarkInProgress StartMark(VisibleMark mark, uint territoryId, long now)
    {
        if (Run == null)
        {
            Run = new HuntTrainRun(now);
            Plugin.PluginLog.Information($"[HuntTrain] Watching for a hunt train after engaging {HuntMarks.Name(mark.Info.MarkId)} in territory {territoryId}.");
        }

        var inProgress = new MarkInProgress(mark.Info, territoryId, mark.Position, now);
        ActiveMarks[mark.ObjectId] = inProgress;
        return inProgress;
    }

    private void FinishMark(ulong objectId, long now)
    {
        if (!ActiveMarks.Remove(objectId, out var mark) || Run == null)
            return;

        Run.AddMark(new HuntMarkFought(mark.Info, mark.TerritoryId, mark.Position, mark.Started, now, mark.RiderIds.ToHashSet()));
        Plugin.PluginLog.Information($"[HuntTrain] {HuntMarks.Name(mark.Info.MarkId)} fought with {mark.RiderIds.Count} players nearby (mark {Run.MarkCount}).");
    }

    private static IEnumerable<ulong> RidersAround(Vector3 markPosition, List<PlayerData> objectPlayers) =>
        objectPlayers
            .Where(player => !player.IsOutOfSight && Vector2.Distance(new Vector2(player.Position.X, player.Position.Z), new Vector2(markPosition.X, markPosition.Z)) <= RiderRadius)
            .Select(player => player.ContentId);

    private string? EndReason(HuntTrainRun run, HuntFrame frame, long now)
    {
        if (frame.IsDuty)
            return "entering a duty";
        if (frame.WorldId != run.WorldId)
            return "changing worlds";
        if (ActiveMarks.Count > 0)
            return null;
        if (now - run.LastMarkAt > QuietEndMilliseconds)
            return "8 minutes without a mark";
        if (run.CityEnteredAt is { } cityEnteredAt && now - cityEnteredAt > CityEndMilliseconds)
            return "3 minutes in a city";
        if (HuntTrainShouts.TyftsSince(run.Started) >= TyftsToEnd)
            return "5 tyft shouts";
        if (run.PartyDisbanded)
            return "the party disbanding";

        return null;
    }

    private void End(string reason, bool waitForSave = false)
    {
        lock (Lock)
            EndLocked(reason, waitForSave);
    }

    private void EndLocked(string reason, bool waitForSave)
    {
        foreach (var objectId in ActiveMarks.Keys.ToList())
            FinishMark(objectId, Now());

        if (Run is not { } run)
            return;

        Run = null;
        Plugin.PluginLog.Information($"[HuntTrain] Hunt train watch ended after {reason} with {run.MarkCount} marks.");
        var shouters = HuntTrainShouts.MapLinkShoutersSince(run.Started - ShoutLeadMilliseconds);
        var save = Task.Run(() => SafeAction.Run(() => HuntTrainSaver.Save(run, shouters), "Failed to save a hunt train."));
        if (waitForSave)
            save.Wait();
    }

    private static long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
}
