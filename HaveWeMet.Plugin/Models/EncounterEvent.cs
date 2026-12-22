using System.Collections.Generic;

namespace HaveWeMet;

public class EncounterEvent
{
    #region Properties

    public int Id { get; init; }

    public int EncounterId { get; init; }

    public EncounterEventType Type { get; init; }

    public uint GameId { get; init; }

    public long Started { get; init; }

    public long Ended { get; init; }

    public int PlayerCount { get; init; }

    public List<uint> YourJobIds { get; init; } = [];

    public List<JobPair> YourJobPairs { get; init; } = [];

    public int? YourDeaths { get; init; }

    public bool Cleared { get; init; }

    public bool Wiped { get; init; }

    #endregion
}

public readonly record struct EncounterEventPlayer(int PlayerId, uint JobId, int? Deaths, List<uint> JobIds, List<JobPair> JobPairs, bool InParty = false)
{
    #region Properties

    public IReadOnlyList<uint> AllJobIds => this.JobIds.Count > 0 ? this.JobIds : [this.JobId];

    #endregion
}

public readonly record struct EventJobs<TOwner>(TOwner Owner, int EncounterId, List<uint> JobIds, long Started);
