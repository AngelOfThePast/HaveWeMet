using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using HaveWeMet.Data;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public sealed record HuntMarkFought(HuntMarkInfo Info, uint TerritoryId, Vector3 Position, long Started, long Ended, HashSet<ulong> RiderIds);

public sealed class HuntTrainRun(long started, long sessionStarted)
{
    #region Fields

    private readonly List<HuntMarkFought> Marks = [];
    private readonly Dictionary<ulong, PlayerData> Riders = [];
    private readonly HashSet<ulong> PartyContentIds = [];
    private readonly List<uint> YourJobs = [];
    private readonly List<HuntTeleport> Teleports = [];

    #endregion

    #region Properties

    public long Started { get; } = started;

    public long SessionStarted { get; } = sessionStarted;

    public long LastMarkAt { get; private set; } = started;

    public uint WorldId { get; private set; }

    public long? CityEnteredAt { get; private set; }

    public bool PartyDisbanded { get; private set; }

    public ulong YourContentId { get; private set; }

    public int MarkCount => Marks.Count;

    public IReadOnlyList<HuntMarkFought> FoughtMarks => Marks;

    public IReadOnlyList<HuntTeleport> TeleportsTaken => Teleports;

    public IReadOnlyList<uint> YourJobIds => YourJobs;

    public IReadOnlyDictionary<ulong, PlayerData> SeenRiders => Riders;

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

    public HuntRunState ToState() =>
        new(Started, SessionStarted, LastMarkAt, WorldId, CityEnteredAt, PartyDisbanded, YourContentId, Marks, Riders, PartyContentIds, YourJobs, Teleports);

    public bool WasInParty(ulong contentId) => PartyContentIds.Contains(contentId);

    public void Note(HuntFrame frame, HashSet<ulong> partyIds, ulong yourContentId, long now)
    {
        if (WorldId == 0)
        {
            WorldId = frame.WorldId;
        }

        if (yourContentId != 0)
        {
            YourContentId = yourContentId;
        }

        if (frame.YourJobId != 0 && !YourJobs.Contains(frame.YourJobId))
        {
            YourJobs.Add(frame.YourJobId);
        }

        if (frame.Landing is { } landing)
        {
            Teleports.Add(new HuntTeleport(landing.TerritoryId, landing.Position.X, landing.Position.Z, now, landing.ByGate, landing.Entrance?.X, landing.Entrance?.Z));
        }

        CityEnteredAt = frame.IsCity ? CityEnteredAt ?? now : null;
        NoteParty(partyIds);
    }

    public void SeeRiders(List<PlayerData> objectPlayers, HashSet<ulong> riderIds)
    {
        foreach (var player in objectPlayers.Where(player => riderIds.Contains(player.ContentId)))
        {
            Riders[player.ContentId] = player;
        }
    }

    public void AddMark(HuntMarkFought mark)
    {
        Marks.Add(mark);
        LastMarkAt = mark.Ended;
    }

    private void NoteParty(HashSet<ulong> partyIds)
    {
        PartyContentIds.UnionWith(partyIds);
        PartyDisbanded = HasOthers(PartyContentIds) && !HasOthers(partyIds);
    }

    private bool HasOthers(HashSet<ulong> contentIds) => contentIds.Any(contentId => contentId != YourContentId);

    #endregion
}
