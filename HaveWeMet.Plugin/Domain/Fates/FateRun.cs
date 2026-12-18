using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace HaveWeMet;

public sealed class FateRun
{
    #region Fields

    private const byte FullProgress = 100;
    private readonly Dictionary<ulong, PlayerData> People = [];
    private readonly HashSet<ulong> PartyContentIds = [];
    private readonly List<uint> YourJobs = [];
    private FateStatus LastStatus;

    #endregion

    #region Properties

    public uint FateId { get; }

    public uint TerritoryId { get; }

    public uint WorldId { get; }

    public Vector3 Center { get; }

    public long Started { get; }

    public long SessionStarted { get; } = SessionClock.Current();

    public long LastInsideAt { get; private set; }

    public ulong YourContentId { get; private set; }

    public bool IsBeaten => !this.LastStatus.HasFailed &&
                            (this.LastStatus.HasEnded ||
                             this.LastStatus.Progress >= FullProgress);

    public string Ending => $"state {this.LastStatus.State}, {this.LastStatus.Progress}%";

    public IReadOnlyList<uint> YourJobIds => this.YourJobs;

    public IReadOnlyCollection<PlayerData> SeenPeople => this.People.Values;

    #endregion

    #region Constructors

    public FateRun(NearbyFate fate, FateFrame frame, long started)
    {
        this.FateId = fate.FateId;
        this.Center = fate.Center;
        this.TerritoryId = frame.TerritoryId;
        this.WorldId = frame.WorldId;
        this.Started = started;
        this.LastInsideAt = started;
    }

    #endregion

    #region Methods

    public bool WasInParty(ulong content_id) => this.PartyContentIds.Contains(content_id);

    public bool IsOver(FateFrame? frame)
    {
        if (frame == null ||
            frame.TerritoryId != this.TerritoryId ||
            frame.WorldId != this.WorldId ||
            !frame.Statuses.TryGetValue(this.FateId, out var status))
        {
            return true;
        }

        this.LastStatus = status;
        return !status.IsOngoing;
    }

    public void Note(NearbyFate current, uint your_job_id, List<PlayerData> object_players, HashSet<ulong> party_ids, ulong your_content_id, long now)
    {
        this.LastInsideAt = now;
        this.PartyContentIds.UnionWith(party_ids);
        if (your_content_id != 0)
        {
            this.YourContentId = your_content_id;
        }

        if (your_job_id != 0 &&
            !this.YourJobs.Contains(your_job_id))
        {
            this.YourJobs.Add(your_job_id);
        }

        foreach (var player in object_players.Where(p => !p.IsOutOfSight &&
                                                         current.Contains(p.Position)))
        {
            this.People[player.ContentId] = player;
        }
    }

    #endregion
}
