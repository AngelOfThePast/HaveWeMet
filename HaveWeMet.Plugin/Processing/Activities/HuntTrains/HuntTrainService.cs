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

    #endregion

    #region Properties

    private Dictionary<ulong, MarkInProgress> ActiveMarks { get; } = [];
    private object Lock { get; } = new();
    private HuntTrainRun? Run { get; set; }
    private HuntTrainRun? SRankRun { get; set; }
    private long? SRankDiedAt { get; set; }

    #endregion

    #region Constructors

    public HuntTrainService()
    {
        var state = HuntInProgress.Take();
        if (state != null)
        {
            this.Run = state.Train == null ? null : HuntTrainRun.Restore(state.Train);
            this.SRankRun = state.SRank == null ? null : HuntTrainRun.Restore(state.SRank);
            this.SRankDiedAt = state.SRankDiedAt;
            HuntShoutWatcher.Restore(state.Shouts);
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
                    this.FinishMark(objectId, state.StoredAt, has_died: false);
                }
            }

            Plugin.PluginLog.Information($"[HuntTrain] Picked up the hunt in progress after {awayFor / 1000} seconds: {this.Run?.MarkCount ?? 0} train marks, {this.SRankRun?.MarkCount ?? 0} S rank marks, {this.ActiveMarks.Count} being fought.");
        }
    }

    #endregion

    #region Start and Stop

    public void Dispose()
    {
        lock (this.Lock)
        {
            if (!this.StoreForNextLoad())
            {
                this.EndTrain("the plugin unloading", wait_for_save: true);
                this.EndSRank("the plugin unloading", wait_for_save: true);
            }
        }
    }

    private bool StoreForNextLoad()
    {
        if (this.Run == null && this.SRankRun == null)
        {
            return true;
        }

        var activeMarks = this.ActiveMarks.Select(e => new MarkInProgressState(e.Key, e.Value.Info, e.Value.TerritoryId, e.Value.Position, e.Value.Started, e.Value.RiderIds))
                                          .ToList();
        return HuntInProgress.Store(new HuntInProgressState(Now(), this.Run?.ToState(), this.SRankRun?.ToState(), this.SRankDiedAt, activeMarks, HuntShoutWatcher.ToState()));
    }

    #endregion

    #region Update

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
            this.LogLanding(frame.Landing);
            this.FollowMarks(frame, object_players, now);
            this.FollowTrain(frame, party_ids, your_content_id, now);
            this.FollowSRank(frame, party_ids, your_content_id, now);
        }
    }

    private void LogLanding(TeleportLanding? landing)
    {
        if (landing != null && this.Run != null)
        {
            var (x, z) = (landing.Position.X, landing.Position.Z);
            var arrival = landing.ByGate ? $"came in through {Aetherytes.NearestGateName(landing.TerritoryId, x, z)}" : $"teleported to {Aetherytes.NearestName(landing.TerritoryId, x, z)}";
            Plugin.PluginLog.Information($"[HuntTrain] You {arrival}.");
        }
    }

    private void FollowMarks(HuntFrame frame, List<PlayerData> object_players, long now)
    {
        foreach (var mark in frame.Marks.Where(m => this.ActiveMarks.ContainsKey(m.ObjectId) || (m.IsEngaged && !m.IsDead)))
        {
            if (!this.ActiveMarks.TryGetValue(mark.ObjectId, out var inProgress))
            {
                inProgress = this.StartMark(mark, frame.TerritoryId, now);
            }

            inProgress.Position = mark.Position;
            inProgress.RiderIds.UnionWith(RidersAround(mark.Position, object_players));
            this.RunFor(inProgress.Info)?.SeeRiders(object_players, inProgress.RiderIds);
            if (mark.IsDead)
            {
                this.FinishMark(mark.ObjectId, now, has_died: true);
            }
        }

        var goneIds = this.ActiveMarks.Keys.Except(frame.Marks.Select(m => m.ObjectId))
                                           .ToList();
        foreach (var goneId in goneIds)
        {
            this.FinishMark(goneId, now, has_died: false);
        }
    }

    private void FollowTrain(HuntFrame frame, HashSet<ulong> party_ids, ulong your_content_id, long now)
    {
        if (this.Run == null)
        {
            return;
        }

        var quietReason = this.IsFighting(false) ? null : QuietReason(this.Run, now);
        var endReason = LeftReason(this.Run, frame, your_content_id) ?? quietReason;
        if (endReason == null)
        {
            this.Run.Note(frame, party_ids, your_content_id, now);
        }
        else
        {
            this.EndTrain(endReason, wait_for_save: false);
        }
    }

    private void FollowSRank(HuntFrame frame, HashSet<ulong> party_ids, ulong your_content_id, long now)
    {
        if (this.SRankRun == null)
        {
            return;
        }

        var endReason = this.SRankEndReason(this.SRankRun, frame, your_content_id, now);
        if (endReason == null)
        {
            this.SRankRun.Note(frame, party_ids, your_content_id, now);
        }
        else
        {
            this.EndSRank(endReason, wait_for_save: false);
        }
    }

    private MarkInProgress StartMark(VisibleMark mark, uint territory_id, long now)
    {
        if (mark.Info.IsSRankFamily)
        {
            var info = mark.Info;
            if (info.Rank == HuntRank.S && this.SRankRun != null)
            {
                this.EndSRank("a new S rank being engaged", wait_for_save: false);
            }

            if (this.SRankRun == null)
            {
                this.SRankRun = new HuntTrainRun(now, SessionClock.Current());
                Plugin.PluginLog.Information($"[HuntTrain] Watching an S rank after engaging {HuntMarks.Name(info.MarkId)} in territory {territory_id}.");
            }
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

    private HuntTrainRun? RunFor(HuntMarkInfo info) => info.IsSRankFamily ? this.SRankRun : this.Run;

    private void FinishMark(ulong object_id, long now, bool has_died)
    {
        this.ActiveMarks.Remove(object_id, out var mark);
        var run = mark == null ? null : this.RunFor(mark.Info);
        if (mark == null || run == null)
        {
            return;
        }

        run.AddMark(new HuntMarkFought(mark.Info, mark.TerritoryId, mark.Position, mark.Started, now, mark.RiderIds.ToHashSet()));
        Plugin.PluginLog.Information($"[HuntTrain] {HuntMarks.Name(mark.Info.MarkId)} fought with {mark.RiderIds.Count} players nearby (mark {run.MarkCount}).");
        if (has_died && mark.Info.Rank == HuntRank.S)
        {
            this.SRankDiedAt = now;
        }
        else if (has_died && mark.Info.Rank == HuntRank.SS)
        {
            this.EndSRank("the SS rank dying", wait_for_save: false);
        }
    }

    private static IEnumerable<ulong> RidersAround(Vector3 mark_position, List<PlayerData> object_players)
    {
        var markSpot = new Vector2(mark_position.X, mark_position.Z);
        return object_players.Where(p => !p.IsOutOfSight && Vector2.Distance(new Vector2(p.Position.X, p.Position.Z), markSpot) <= RiderRadius)
                             .Select(p => p.ContentId);
    }

    private bool IsFighting(bool s_rank_family)
    {
        return this.ActiveMarks.Values.Any(m => m.Info.IsSRankFamily == s_rank_family);
    }

    private string? SRankEndReason(HuntTrainRun run, HuntFrame frame, ulong your_content_id, long now)
    {
        var leftReason = LeftReason(run, frame, your_content_id);
        if (leftReason != null || this.IsFighting(true))
        {
            return leftReason;
        }

        if (this.SRankDiedAt != null && !HuntShoutWatcher.SsSpawnedSince(this.SRankDiedAt.Value))
        {
            return now - this.SRankDiedAt > SsMessageWaitMilliseconds ? "the S rank dying with no SS" : null;
        }

        return QuietReason(run, now);
    }

    private static string? LeftReason(HuntTrainRun run, HuntFrame frame, ulong your_content_id)
    {
        if (your_content_id != 0 && run.YourContentId != 0 && your_content_id != run.YourContentId)
        {
            return "changing characters";
        }

        if (frame.IsDuty)
        {
            return "entering a duty";
        }

        return run.WorldId != 0 && frame.WorldId != run.WorldId ? "changing worlds" : null;
    }

    private static string? QuietReason(HuntTrainRun run, long now)
    {
        if (now - run.LastMarkAt > QuietEndMilliseconds)
        {
            return "8 minutes without a mark";
        }

        if (now - run.CityEnteredAt > CityEndMilliseconds)
        {
            return "3 minutes in a city";
        }

        if (run.PartyDisbanded && HuntShoutWatcher.TyftsSince(run.Started) >= TyftsToEnd)
        {
            return "5 tyfts and the party disbanding";
        }

        return null;
    }

    private void EndTrain(string reason, bool wait_for_save)
    {
        var trainMarkIds = this.ActiveMarks.Where(m => !m.Value.Info.IsSRankFamily)
                                           .Select(m => m.Key)
                                           .ToList();
        foreach (var objectId in trainMarkIds)
        {
            this.FinishMark(objectId, Now(), has_died: false);
        }

        var run = this.Run;
        if (run == null)
        {
            return;
        }

        this.Run = null;
        Plugin.PluginLog.Information($"[HuntTrain] Hunt train watch ended after {reason} with {run.MarkCount} marks.");
        var shouters = HuntShoutWatcher.MapLinkShoutersSince(run.Started - ShoutLeadMilliseconds);
        RunSave(() => HuntTrainSaver.SaveTrain(run, shouters), wait_for_save);
    }

    private void EndSRank(string reason, bool wait_for_save)
    {
        var run = this.SRankRun;
        if (run == null)
        {
            return;
        }

        this.SRankRun = null;
        this.SRankDiedAt = null;

        var sRankMarks = this.ActiveMarks.Where(m => m.Value.Info.IsSRankFamily)
                                         .ToList();
        foreach (var (objectId, mark) in sRankMarks)
        {
            this.ActiveMarks.Remove(objectId);
            run.AddMark(new HuntMarkFought(mark.Info, mark.TerritoryId, mark.Position, mark.Started, Now(), mark.RiderIds.ToHashSet()));
        }

        Plugin.PluginLog.Information($"[HuntTrain] S rank watch ended after {reason} with {run.MarkCount} marks.");
        RunSave(() => HuntTrainSaver.SaveSRank(run), wait_for_save);
    }

    private static void RunSave(Action save, bool wait_for_save)
    {
        var saveTask = Task.Run(() => SafeAction.Run(save, "Failed to save a hunt."));
        if (wait_for_save)
        {
            saveTask.Wait();
        }
    }

    private static long Now() => DateTimeOffset.UtcNow.ToUnixTimeMilliseconds();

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
