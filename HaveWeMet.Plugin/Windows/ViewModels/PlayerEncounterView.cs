using System.Collections.Generic;
using HaveWeMet.Data;
using HaveWeMet.Domain;
using HaveWeMet.Models;

namespace HaveWeMet.Windows.ViewModels;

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

    public IReadOnlyList<uint> AllJobIds => JobIds.Count > 0 ? JobIds : [JobId];

    public IReadOnlyList<uint> MarkerIds { get; set; } = [];

    public int? FloorReached { get; init; }

    public EncounterEvent? Raid { get; init; }

    public int MeetingId { get; init; }

    public FarmParty? Farm { get; init; }

    public int FarmRunCount { get; init; }

    public PvpMatchResult? Pvp { get; init; }

    public bool IsRanked { get; init; }

    public bool IsHuntTrain { get; init; }

    public bool IsFateFarm { get; init; }

    public uint? RaidGameId => Raid?.GameId;

    #endregion
}
