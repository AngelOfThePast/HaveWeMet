using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using System.Threading.Tasks;

namespace HaveWeMet;

public class HuntTrainService
{
    #region Fields

    private const float RiderRadius = 50f;
    private const long QuietEndMilliseconds = 480000;
    private const long CityEndMilliseconds = 180000;
    private const long ShoutLeadMilliseconds = 480000;
    private const long SsMessageWaitMilliseconds = 20000;
    private const int TyftsToEnd = 5;
    private readonly Dictionary<ulong, MarkInProgress> ActiveMarks = [];
    private readonly object Lock = new();
    private HuntTrainRun? Run;
    private HuntTrainRun? SRankRun;
    private long? SRankDiedAt;

    #endregion

    #region Constructors

    public HuntTrainService()
    {
        if (HuntInProgress.Take() is { } state)
        {
            this.Resume(state);
        }
    }

    #endregion

    #region Methods

    public void Dispose()
    {
        lock (this.Lock)
        {
            if (this.StoreForNextLoad())
            {
                return;
            }

            this.EndTrain("the plugin unloading", wait_for_save: true);
            this.EndSRank("the plugin unloading", wait_for_save: true);
        }
    }

    private bool StoreForNextLoad()
    {
        if (this.Run == null &&
            this.SRankRun == null)
        {
            return true;
        }

        var activeMarks = this.ActiveMarks.Select(e => new MarkInProgressState(e.Key, e.Value.Info, e.Value.TerritoryId, e.Value.Position, e.Value.Started, e.Value.RiderIds))
                                          .ToList();
        return HuntInProgress.Store(new HuntInProgressState(Now(), this.Run?.ToState(), this.SRankRun?.ToState(), this.SRankDiedAt, activeMarks, HuntTrainShouts.ToState()));
    }

    private void Resume(HuntInProgressState state)
    {
        this.Run = state.Train is { } train ? HuntTrainRun.Restore(train) : null;
        this.SRankRun = state.SRank is { } sRank ? HuntTrainRun.Restore(sRank) : null;
        this.SRankDiedAt = state.SRankDiedAt;
        HuntTrainShouts.Restore(state.Shouts);
        foreach (var mark in state.ActiveMarks)
        {
            var inProgress = new MarkInProgress(mark.Info, mark.TerritoryId, mark.Position, mark.Started);
            inProgress.RiderIds.UnionWith(mark.RiderIds);
            this.ActiveMarks[mark.ObjectId] = inProgress;
        }

        var awayFor = Now() - state.StoredAt;
        if (awayFor > QuietEndMilliseconds)
        {
            foreach (var objectId in this.ActiveMarks.Keys.ToList())
            {
                this.FinishMark(objectId, state.StoredAt, died: false);
            }
        }

        Plugin.PluginLog.Information($"[HuntTrain] Picked up the hunt in progress after {awayFor / 1000} seconds: {this.Run?.MarkCount ?? 0} train marks, {this.SRankRun?.MarkCount ?? 0} S rank marks, {this.ActiveMarks.Count} being fought.");
    }

    public void Update(HuntFrame? frame, List<PlayerData> object_players, HashSet<ulong> party_ids, ulong your_content_id)
    {
        lock (this.Lock)
        {
            if (frame == null)
            {
                this.EndTrain("hunt tracking being turned off", wait_for_save: false);
                this.EndSRank("hunt tracking being turned off", wait_for_save: false);
                return;
            }

            var now = Now();
            if (frame.Landing is { } landing &&
                this.Run != null)
            {
                Plugin.PluginLog.Information(landing.ByGate
                                ? $"[HuntTrain] You came in through {Aetherytes.NearestGateName(landing.TerritoryId, landing.Position.X, landing.Position.Z)}."
                                : $"[HuntTrain] You teleported to {Aetherytes.NearestName(landing.TerritoryId, landing.Position.X, landing.Position.Z)}.");
            }

            this.WatchMarks(frame, object_players, now);
            if (this.Run is { } run)
            {
                if (this.TrainEndReason(run, frame, your_content_id, now) is { } reason)
                {
                    this.EndTrain(reason, wait_for_save: false);
                }
                else
                {
                    run.Note(frame, party_ids, your_content_id, now);
                }
            }

            if (this.SRankRun is { } sRankRun)
            {
                if (this.SRankEndReason(sRankRun, frame, your_content_id, now) is { } reason)
                {
                    this.EndSRank(reason, wait_for_save: false);
                }
                else
                {
                    sRankRun.Note(frame, party_ids, your_content_id, now);
                }
            }
        }
    }

    private void WatchMarks(HuntFrame frame, List<PlayerData> object_players, long now)
    {
        var seenIds = new HashSet<ulong>();
        foreach (var mark in frame.Marks)
        {
            seenIds.Add(mark.ObjectId);
            if (!this.ActiveMarks.TryGetValue(mark.ObjectId, out var inProgress))
            {
                if (!mark.IsEngaged ||
                    mark.IsDead)
                {
                    continue;
                }

                inProgress = this.StartMark(mark, frame.TerritoryId, now);
            }

            inProgress.Position = mark.Position;
            inProgress.RiderIds.UnionWith(RidersAround(mark.Position, object_players));
            this.RunFor(inProgress.Info)?.SeeRiders(object_players, inProgress.RiderIds);
            if (mark.IsDead)
            {
                this.FinishMark(mark.ObjectId, now, died: true);
            }
        }

        foreach (var goneId in this.ActiveMarks.Keys.Where(i => !seenIds.Contains(i))
                                                    .ToList())
        {
            this.FinishMark(goneId, now, died: false);
        }
    }

    private MarkInProgress StartMark(VisibleMark mark, uint territory_id, long now)
    {
        if (mark.Info.IsSRankFamily)
        {
            this.StartSRank(mark.Info, territory_id, now);
        }
        else if (this.Run == null)
        {
            this.Run = new HuntTrainRun(now, SessionClock.Current());
            Plugin.PluginLog.Information($"[HuntTrain] Watching for a hunt train after engaging {HuntMarks.Name(mark.Info.MarkId)} in territory {territory_id}.");
        }

        var inProgress = new MarkInProgress(mark.Info, territory_id, mark.Position, now);
        this.ActiveMarks[mark.ObjectId] = inProgress;
        return inProgress;
    }

    private void StartSRank(HuntMarkInfo info, uint territory_id, long now)
    {
        if (info.Rank == HuntRank.S &&
            this.SRankRun != null)
        {
            this.EndSRank("a new S rank being engaged", wait_for_save: false);
        }

        if (this.SRankRun != null)
        {
            return;
        }

        this.SRankRun = new HuntTrainRun(now, SessionClock.Current());
        Plugin.PluginLog.Information($"[HuntTrain] Watching an S rank after engaging {HuntMarks.Name(info.MarkId)} in territory {territory_id}.");
    }

    private HuntTrainRun? RunFor(HuntMarkInfo info)
    {
        return info.IsSRankFamily ? this.SRankRun : this.Run;
    }

    private void FinishMark(ulong object_id, long now, bool died)
    {
        if (!this.ActiveMarks.Remove(object_id, out var mark) ||
            this.RunFor(mark.Info) is not { } run)
        {
            return;
        }

        run.AddMark(new HuntMarkFought(mark.Info, mark.TerritoryId, mark.Position, mark.Started, now, mark.RiderIds.ToHashSet()));
        Plugin.PluginLog.Information($"[HuntTrain] {HuntMarks.Name(mark.Info.MarkId)} fought with {mark.RiderIds.Count} players nearby (mark {run.MarkCount}).");
        if (!died)
        {
            return;
        }

        if (mark.Info.Rank == HuntRank.S)
        {
            this.SRankDiedAt = now;
        }
        else if (mark.Info.Rank == HuntRank.SS)
        {
            this.EndSRank("the SS rank dying", wait_for_save: false);
        }
    }

    private static IEnumerable<ulong> RidersAround(Vector3 mark_position, List<PlayerData> object_players)
    {
        return object_players
            .Where(p => !p.IsOutOfSight &&
                        Vector2.Distance(new Vector2(p.Position.X, p.Position.Z), new Vector2(mark_position.X, mark_position.Z)) <= RiderRadius)
            .Select(p => p.ContentId);
    }

    private bool IsFighting(bool s_rank_family)
    {
        return this.ActiveMarks.Values.Any(m => m.Info.IsSRankFamily == s_rank_family);
    }

    private string? TrainEndReason(HuntTrainRun run, HuntFrame frame, ulong your_content_id, long now)
    {
        return LeftReason(run, frame, your_content_id) ?? (this.IsFighting(false) ? null : QuietReason(run, now));
    }

    private string? SRankEndReason(HuntTrainRun run, HuntFrame frame, ulong your_content_id, long now)
    {
        if (LeftReason(run, frame, your_content_id) is { } left)
        {
            return left;
        }

        if (this.IsFighting(true))
        {
            return null;
        }

        if (this.SRankDiedAt is { } diedAt &&
            !HuntTrainShouts.SsSpawnedSince(diedAt))
        {
            return now - diedAt > SsMessageWaitMilliseconds ? "the S rank dying with no SS" : null;
        }

        return QuietReason(run, now);
    }

    private static string? LeftReason(HuntTrainRun run, HuntFrame frame, ulong your_content_id)
    {
        if (your_content_id != 0 &&
            run.YourContentId != 0 &&
            your_content_id != run.YourContentId)
        {
            return "changing characters";
        }

        if (frame.IsDuty)
        {
            return "entering a duty";
        }

        return run.WorldId != 0 &&
               frame.WorldId != run.WorldId ? "changing worlds" : null;
    }

    private static string? QuietReason(HuntTrainRun run, long now)
    {
        if (now - run.LastMarkAt > QuietEndMilliseconds)
        {
            return "8 minutes without a mark";
        }

        if (run.CityEnteredAt is { } cityEnteredAt &&
            now - cityEnteredAt > CityEndMilliseconds)
        {
            return "3 minutes in a city";
        }

        if (run.PartyDisbanded &&
            HuntTrainShouts.TyftsSince(run.Started) >= TyftsToEnd)
        {
            return "5 tyfts and the party disbanding";
        }

        return null;
    }

    private void FinishTrainMarks()
    {
        foreach (var objectId in this.ActiveMarks.Where(e => !e.Value.Info.IsSRankFamily)
                                                 .Select(e => e.Key)
                                                 .ToList())
        {
            this.FinishMark(objectId, Now(), died: false);
        }
    }

    private void EndTrain(string reason, bool wait_for_save)
    {
        this.FinishTrainMarks();
        if (this.Run is not { } run)
        {
            return;
        }

        this.Run = null;
        Plugin.PluginLog.Information($"[HuntTrain] Hunt train watch ended after {reason} with {run.MarkCount} marks.");
        var shouters = HuntTrainShouts.MapLinkShoutersSince(run.Started - ShoutLeadMilliseconds);
        RunSave(() => HuntTrainSaver.SaveTrain(run, shouters), wait_for_save);
    }

    private void EndSRank(string reason, bool wait_for_save)
    {
        if (this.SRankRun is not { } run)
        {
            return;
        }

        this.SRankRun = null;
        this.SRankDiedAt = null;
        this.FinishActiveMarksOf(run);
        Plugin.PluginLog.Information($"[HuntTrain] S rank watch ended after {reason} with {run.MarkCount} marks.");
        RunSave(() => HuntTrainSaver.SaveSRank(run), wait_for_save);
    }

    private void FinishActiveMarksOf(HuntTrainRun run)
    {
        foreach (var (objectId, mark) in this.ActiveMarks.Where(e => e.Value.Info.IsSRankFamily)
                                                         .ToList())
        {
            this.ActiveMarks.Remove(objectId);
            run.AddMark(new HuntMarkFought(mark.Info, mark.TerritoryId, mark.Position, mark.Started, Now(), mark.RiderIds.ToHashSet()));
        }
    }

    private static void RunSave(Action save, bool wait_for_save)
    {
        var task = Task.Run(() => SafeAction.Run(save, "Failed to save a hunt."));
        if (wait_for_save)
        {
            task.Wait();
        }
    }

    private static long Now()
    {
        return DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();
    }

    #endregion

    #region Nested Classes

    private sealed class MarkInProgress
    {
        #region Properties

        public HuntMarkInfo Info { get; }

        public uint TerritoryId { get; }

        public Vector3 Position { get; set; }

        public long Started { get; }

        public HashSet<ulong> RiderIds { get; } = [];

        #endregion

        #region Constructors

        public MarkInProgress(HuntMarkInfo info, uint territory_id, Vector3 position, long started)
        {
            this.Info = info;
            this.TerritoryId = territory_id;
            this.Position = position;
            this.Started = started;
        }

        #endregion
    }

    #endregion
}
