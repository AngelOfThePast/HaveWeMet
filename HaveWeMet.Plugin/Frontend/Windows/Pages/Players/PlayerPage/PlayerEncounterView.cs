using System.Collections.Generic;

namespace HaveWeMet;

public class PlayerEncounterView
{
    #region Properties

    public int Id { get; set; }

    public string Time { get; init; } = null!;

    public string Duration { get; init; } = null!;

    public uint JobId { get; init; }

    public string Level { get; init; } = null!;

    public string Location { get; init; } = null!;

    public int EncounterId { get; init; }

    public bool Cleared { get; set; }

    public uint TerritoryTypeId { get; init; }

    public string LocationName { get; init; } = string.Empty;

    public LocationType LocationType { get; init; }

    public long CreatedAt { get; init; }

    public IReadOnlyList<uint> JobIds { get; init; } = [];

    public IReadOnlyList<uint> YourJobIds { get; init; } = [];

    public IReadOnlyList<uint> AllJobIds => this.JobIds.Count > 0 ? this.JobIds : [this.JobId];

    public IReadOnlyList<uint> MarkerIds { get; set; } = [];

    public int? FloorReached { get; init; }

    public EncounterEvent? Raid { get; init; }

    public int MeetingId { get; init; }

    public RunGroup? GroupedRuns { get; init; }

    public int GroupedRunCount { get; init; }

    public PvpOutcome? MatchOutcome { get; init; }

    public bool IsRanked { get; init; }

    public bool IsHuntTrain { get; init; }

    public bool IsFateFarm { get; init; }

    public uint? RaidGameId => this.Raid?.GameId;

    #endregion
}
