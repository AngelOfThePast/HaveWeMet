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
    private const long SsMessageWaitMilliseconds = 20000;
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
    private HuntTrainRun? SRankRun;
    private long? SRankDiedAt;

    public void Dispose()
    {
        lock (Lock)
        {
            EndTrain("the plugin unloading", waitForSave: true);
            EndSRank("the plugin unloading", waitForSave: true);
        }
    }

    public void Update(HuntFrame? frame, List<PlayerData> objectPlayers, HashSet<ulong> partyIds, ulong yourContentId)
    {
        lock (Lock)
        {
            if (frame == null)
            {
                EndTrain("hunt tracking being turned off", waitForSave: false);
                EndSRank("hunt tracking being turned off", waitForSave: false);
                return;
            }

            var now = Now();
            WatchMarks(frame, objectPlayers, now);
            if (Run is { } run)
            {
                run.Note(frame, partyIds, yourContentId, now);
                if (TrainEndReason(run, frame, now) is { } reason)
                    EndTrain(reason, waitForSave: false);
            }

            if (SRankRun is { } sRankRun)
            {
                sRankRun.Note(frame, partyIds, yourContentId, now);
                if (SRankEndReason(sRankRun, frame, now) is { } reason)
                    EndSRank(reason, waitForSave: false);
            }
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
            RunFor(inProgress.Info)?.SeeRiders(objectPlayers, inProgress.RiderIds);
            if (mark.IsDead)
                FinishMark(mark.ObjectId, now, died: true);
        }

        foreach (var goneId in ActiveMarks.Keys.Where(id => !seenIds.Contains(id)).ToList())
            FinishMark(goneId, now, died: false);
    }

    private MarkInProgress StartMark(VisibleMark mark, uint territoryId, long now)
    {
        if (mark.Info.IsSRankFamily)
            StartSRank(mark.Info, territoryId, now);
        else if (Run == null)
        {
            Run = new HuntTrainRun(now);
            Plugin.PluginLog.Information($"[HuntTrain] Watching for a hunt train after engaging {HuntMarks.Name(mark.Info.MarkId)} in territory {territoryId}.");
        }

        var inProgress = new MarkInProgress(mark.Info, territoryId, mark.Position, now);
        ActiveMarks[mark.ObjectId] = inProgress;
        return inProgress;
    }

    private void StartSRank(HuntMarkInfo info, uint territoryId, long now)
    {
        if (info.Rank == HuntRank.S && SRankRun != null)
            EndSRank("a new S rank being engaged", waitForSave: false);
        if (SRankRun != null)
            return;

        SRankRun = new HuntTrainRun(now);
        Plugin.PluginLog.Information($"[HuntTrain] Watching an S rank after engaging {HuntMarks.Name(info.MarkId)} in territory {territoryId}.");
    }

    private HuntTrainRun? RunFor(HuntMarkInfo info) => info.IsSRankFamily ? SRankRun : Run;

    private void FinishMark(ulong objectId, long now, bool died)
    {
        if (!ActiveMarks.Remove(objectId, out var mark) || RunFor(mark.Info) is not { } run)
            return;

        run.AddMark(new HuntMarkFought(mark.Info, mark.TerritoryId, mark.Position, mark.Started, now, mark.RiderIds.ToHashSet()));
        Plugin.PluginLog.Information($"[HuntTrain] {HuntMarks.Name(mark.Info.MarkId)} fought with {mark.RiderIds.Count} players nearby (mark {run.MarkCount}).");
        if (!died)
            return;

        if (mark.Info.Rank == HuntRank.S)
            SRankDiedAt = now;
        else if (mark.Info.Rank == HuntRank.SS)
            EndSRank("the SS rank dying", waitForSave: false);
    }

    private static IEnumerable<ulong> RidersAround(Vector3 markPosition, List<PlayerData> objectPlayers) =>
        objectPlayers
            .Where(player => !player.IsOutOfSight && Vector2.Distance(new Vector2(player.Position.X, player.Position.Z), new Vector2(markPosition.X, markPosition.Z)) <= RiderRadius)
            .Select(player => player.ContentId);

    private bool IsFighting(bool sRankFamily) => ActiveMarks.Values.Any(mark => mark.Info.IsSRankFamily == sRankFamily);

    private string? TrainEndReason(HuntTrainRun run, HuntFrame frame, long now) =>
        LeftReason(run, frame) ?? (IsFighting(false) ? null : QuietReason(run, now));

    private string? SRankEndReason(HuntTrainRun run, HuntFrame frame, long now)
    {
        if (LeftReason(run, frame) is { } left)
            return left;
        if (IsFighting(true))
            return null;
        if (SRankDiedAt is { } diedAt && !HuntTrainShouts.SsSpawnedSince(diedAt))
            return now - diedAt > SsMessageWaitMilliseconds ? "the S rank dying with no SS" : null;

        return QuietReason(run, now);
    }

    private static string? LeftReason(HuntTrainRun run, HuntFrame frame)
    {
        if (frame.IsDuty)
            return "entering a duty";
        return frame.WorldId != run.WorldId ? "changing worlds" : null;
    }

    private static string? QuietReason(HuntTrainRun run, long now)
    {
        if (now - run.LastMarkAt > QuietEndMilliseconds)
            return "8 minutes without a mark";
        if (run.CityEnteredAt is { } cityEnteredAt && now - cityEnteredAt > CityEndMilliseconds)
            return "3 minutes in a city";
        if (run.PartyDisbanded && HuntTrainShouts.TyftsSince(run.Started) >= TyftsToEnd)
            return "5 tyft shouts and the party disbanding";

        return null;
    }

    private void FinishTrainMarks()
    {
        foreach (var objectId in ActiveMarks.Where(entry => !entry.Value.Info.IsSRankFamily).Select(entry => entry.Key).ToList())
            FinishMark(objectId, Now(), died: false);
    }

    private void EndTrain(string reason, bool waitForSave)
    {
        FinishTrainMarks();
        if (Run is not { } run)
            return;

        Run = null;
        Plugin.PluginLog.Information($"[HuntTrain] Hunt train watch ended after {reason} with {run.MarkCount} marks.");
        var shouters = HuntTrainShouts.MapLinkShoutersSince(run.Started - ShoutLeadMilliseconds);
        RunSave(() => HuntTrainSaver.SaveTrain(run, shouters), waitForSave);
    }

    private void EndSRank(string reason, bool waitForSave)
    {
        if (SRankRun is not { } run)
            return;

        SRankRun = null;
        SRankDiedAt = null;
        FinishActiveMarksOf(run);
        Plugin.PluginLog.Information($"[HuntTrain] S rank watch ended after {reason} with {run.MarkCount} marks.");
        RunSave(() => HuntTrainSaver.SaveSRank(run), waitForSave);
    }

    private void FinishActiveMarksOf(HuntTrainRun run)
    {
        foreach (var (objectId, mark) in ActiveMarks.Where(entry => entry.Value.Info.IsSRankFamily).ToList())
        {
            ActiveMarks.Remove(objectId);
            run.AddMark(new HuntMarkFought(mark.Info, mark.TerritoryId, mark.Position, mark.Started, Now(), mark.RiderIds.ToHashSet()));
        }
    }

    private static void RunSave(Action save, bool waitForSave)
    {
        var task = Task.Run(() => SafeAction.Run(save, "Failed to save a hunt."));
        if (waitForSave)
            task.Wait();
    }

    private static long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
}
