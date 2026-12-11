using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using HaveWeMet.Data;

namespace HaveWeMet.Domain;

public sealed record HuntMarkFought(HuntMarkInfo Info, uint TerritoryId, Vector3 Position, long Started, long Ended, HashSet<ulong> RiderIds);

public sealed class HuntTrainRun(long started)
{
    private readonly List<HuntMarkFought> Marks = [];
    private readonly Dictionary<ulong, PlayerData> Riders = [];
    private readonly HashSet<ulong> PartyContentIds = [];
    private readonly List<uint> YourJobs = [];
    private bool HadParty;

    public long Started { get; } = started;
    public long SessionStarted { get; } = SessionClock.Current();
    public long LastMarkAt { get; private set; } = started;
    public uint WorldId { get; private set; }
    public long? CityEnteredAt { get; private set; }
    public bool PartyDisbanded { get; private set; }
    public ulong YourContentId { get; private set; }

    public int MarkCount => Marks.Count;

    public IReadOnlyList<HuntMarkFought> FoughtMarks => Marks;

    public IReadOnlyList<uint> YourJobIds => YourJobs;

    public IReadOnlyDictionary<ulong, PlayerData> SeenRiders => Riders;

    public bool WasInParty(ulong contentId) => PartyContentIds.Contains(contentId);

    public void Note(HuntFrame frame, HashSet<ulong> partyIds, ulong yourContentId, long now)
    {
        if (WorldId == 0)
            WorldId = frame.WorldId;
        if (yourContentId != 0)
            YourContentId = yourContentId;
        if (frame.YourJobId != 0 && !YourJobs.Contains(frame.YourJobId))
            YourJobs.Add(frame.YourJobId);

        CityEnteredAt = frame.IsCity ? CityEnteredAt ?? now : null;
        NoteParty(frame.PartySize, partyIds);
    }

    public void SeeRiders(List<PlayerData> objectPlayers, HashSet<ulong> riderIds)
    {
        foreach (var player in objectPlayers.Where(player => riderIds.Contains(player.ContentId)))
            Riders[player.ContentId] = player;
    }

    public void AddMark(HuntMarkFought mark)
    {
        Marks.Add(mark);
        LastMarkAt = mark.Ended;
    }

    private void NoteParty(int partySize, HashSet<ulong> partyIds)
    {
        PartyContentIds.UnionWith(partyIds);
        if (partySize > 1)
            HadParty = true;
        else if (HadParty)
            PartyDisbanded = true;
    }
}
