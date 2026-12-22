using System.Collections.Generic;

namespace HaveWeMet;

public class PlayerEncounter
{
    #region Properties

    public int Id { get; set; }

    public long Created { get; set; }

    public long Updated { get; set; }

    public int PlayerId { get; set; }

    public int EncounterId { get; init; }

    public uint JobId { get; init; }

    public byte JobLvl { get; init; }

    public long Ended { get; set; }

    public int? Deaths { get; init; }

    public List<uint> MarkerIds { get; init; } = [];

    public List<uint> JobIds { get; init; } = [];

    public List<JobPair> JobPairs { get; init; } = [];

    public int? MiscInt1 { get; init; }

    public int? MiscInt2 { get; init; }

    public int? MiscInt3 { get; init; }

    public int? MiscInt4 { get; init; }

    public int? MiscInt5 { get; init; }

    public int? MiscInt6 { get; init; }

    public int? MiscInt7 { get; init; }

    public int? MiscInt8 { get; init; }

    public int? MiscInt9 { get; init; }

    public int? MiscInt10 { get; init; }

    public bool InParty { get; init; }

    public float? X { get; init; }

    public float? Z { get; init; }

    public uint? MapId { get; init; }

    public IReadOnlyList<uint> AllJobIds => this.JobIds.Count > 0 ? this.JobIds : [this.JobId];

    #endregion
}
