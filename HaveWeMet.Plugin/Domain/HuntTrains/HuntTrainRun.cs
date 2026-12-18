using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace HaveWeMet;

public sealed record HuntMarkFought(HuntMarkInfo Info, uint TerritoryId, Vector3 Position, long Started, long Ended, HashSet<ulong> RiderIds);

public sealed class HuntTrainRun
{
    #region Fields

    private readonly List<HuntMarkFought> Marks = [];
    private readonly Dictionary<ulong, PlayerData> Riders = [];
    private readonly HashSet<ulong> PartyContentIds = [];
    private readonly List<uint> YourJobs = [];
    private readonly List<HuntTeleport> Teleports = [];

    #endregion

    #region Properties

    public long Started { get; }

    public long SessionStarted { get; }

    public long LastMarkAt { get; private set; }

    public uint WorldId { get; private set; }

    public long? CityEnteredAt { get; private set; }

    public bool PartyDisbanded { get; private set; }

    public ulong YourContentId { get; private set; }

    public int MarkCount => this.Marks.Count;

    public IReadOnlyList<HuntMarkFought> FoughtMarks => this.Marks;

    public IReadOnlyList<HuntTeleport> TeleportsTaken => this.Teleports;

    public IReadOnlyList<uint> YourJobIds => this.YourJobs;

    public IReadOnlyDictionary<ulong, PlayerData> SeenRiders => this.Riders;

    #endregion

    #region Constructors

    public HuntTrainRun(long started, long session_started)
    {
        this.Started = started;
        this.LastMarkAt = started;
        this.SessionStarted = session_started;
    }

    #endregion

    #region Methods

    public static HuntTrainRun Restore(HuntRunState state)
    {
        var run = new HuntTrainRun(state.Started, state.SessionStarted)
        {
            LastMarkAt = state.LastMarkAt,
            WorldId = state.WorldId,
            CityEnteredAt = state.CityEnteredAt,
            PartyDisbanded = state.PartyDisbanded,
            YourContentId = state.YourContentId,
        };
        run.Marks.AddRange(state.Marks);
        run.YourJobs.AddRange(state.YourJobs);
        run.Teleports.AddRange(state.Teleports ?? []);
        run.PartyContentIds.UnionWith(state.PartyContentIds);
        foreach (var (contentId, rider) in state.Riders)
        {
            run.Riders[contentId] = rider;
        }

        return run;
    }

    public HuntRunState ToState()
    {
        return new(this.Started, this.SessionStarted, this.LastMarkAt, this.WorldId, this.CityEnteredAt, this.PartyDisbanded, this.YourContentId, this.Marks, this.Riders, this.PartyContentIds, this.YourJobs, this.Teleports);
    }

    public bool WasInParty(ulong content_id) => this.PartyContentIds.Contains(content_id);

    public void Note(HuntFrame frame, HashSet<ulong> party_ids, ulong your_content_id, long now)
    {
        if (this.WorldId == 0)
        {
            this.WorldId = frame.WorldId;
        }

        if (your_content_id != 0)
        {
            this.YourContentId = your_content_id;
        }

        if (frame.YourJobId != 0 &&
            !this.YourJobs.Contains(frame.YourJobId))
        {
            this.YourJobs.Add(frame.YourJobId);
        }

        if (frame.Landing is { } landing)
        {
            this.Teleports.Add(new HuntTeleport(landing.TerritoryId, landing.Position.X, landing.Position.Z, now, landing.ByGate, landing.Entrance?.X, landing.Entrance?.Z));
        }

        this.CityEnteredAt = frame.IsCity ? this.CityEnteredAt ?? now : null;
        this.NoteParty(party_ids);
    }

    public void SeeRiders(List<PlayerData> object_players, HashSet<ulong> rider_ids)
    {
        foreach (var player in object_players.Where(p => rider_ids.Contains(p.ContentId)))
        {
            this.Riders[player.ContentId] = player;
        }
    }

    public void AddMark(HuntMarkFought mark)
    {
        this.Marks.Add(mark);
        this.LastMarkAt = mark.Ended;
    }

    private void NoteParty(HashSet<ulong> party_ids)
    {
        this.PartyContentIds.UnionWith(party_ids);
        this.PartyDisbanded = this.HasOthers(this.PartyContentIds) &&
                              !this.HasOthers(party_ids);
    }

    private bool HasOthers(HashSet<ulong> content_ids)
    {
        return content_ids.Any(c => c != this.YourContentId);
    }

    #endregion
}
