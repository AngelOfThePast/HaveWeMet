using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using HaveWeMet.Data;

namespace HaveWeMet.Domain;

public sealed class FateRun(NearbyFate fate, FateFrame frame, long started)
{
    #region Fields

    private const byte FullProgress = 100;
    private readonly Dictionary<ulong, PlayerData> People = [];
    private readonly HashSet<ulong> PartyContentIds = [];
    private readonly List<uint> YourJobs = [];
    private FateStatus LastStatus;

    #endregion

    #region Properties

    public uint FateId { get; } = fate.FateId;

    public uint TerritoryId { get; } = frame.TerritoryId;

    public uint WorldId { get; } = frame.WorldId;

    public Vector3 Center { get; } = fate.Center;

    public long Started { get; } = started;

    public long SessionStarted { get; } = SessionClock.Current();

    public long LastInsideAt { get; private set; } = started;

    public ulong YourContentId { get; private set; }

    public bool IsBeaten => !LastStatus.HasFailed && (LastStatus.HasEnded || LastStatus.Progress >= FullProgress);

    public string Ending => $"state {LastStatus.State}, {LastStatus.Progress}%";

    public IReadOnlyList<uint> YourJobIds => YourJobs;

    public IReadOnlyCollection<PlayerData> SeenPeople => People.Values;

    #endregion

    #region Methods

    public bool WasInParty(ulong contentId) => PartyContentIds.Contains(contentId);

    public bool IsOver(FateFrame? frame)
    {
        if (frame == null || frame.TerritoryId != TerritoryId || frame.WorldId != WorldId || !frame.Statuses.TryGetValue(FateId, out var status))
        {
            return true;
        }

        LastStatus = status;
        return !status.IsOngoing;
    }

    public void Note(NearbyFate current, uint yourJobId, List<PlayerData> objectPlayers, HashSet<ulong> partyIds, ulong yourContentId, long now)
    {
        LastInsideAt = now;
        PartyContentIds.UnionWith(partyIds);
        if (yourContentId != 0)
        {
            YourContentId = yourContentId;
        }

        if (yourJobId != 0 && !YourJobs.Contains(yourJobId))
        {
            YourJobs.Add(yourJobId);
        }

        foreach (var player in objectPlayers.Where(player => !player.IsOutOfSight && current.Contains(player.Position)))
        {
            People[player.ContentId] = player;
        }
    }

    #endregion
}
