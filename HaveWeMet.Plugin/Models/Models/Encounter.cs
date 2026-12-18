using System.Collections.Generic;
using Dapper.Contrib.Extensions;

namespace HaveWeMet;

public class Encounter
{
    #region Properties

    public int Id { get; set; }

    public uint TerritoryTypeId { get; set; }

    public long Ended { get; set; }

    public bool Cleared { get; set; }

    public List<uint> YourJobIds { get; set; } = [];

    public List<JobPair> YourJobPairs { get; set; } = [];

    public int? Wipes { get; set; }

    public int? YourDeaths { get; set; }

    public ulong? YourContentId { get; set; }

    public int? MiscInt1 { get; set; }

    public int? MiscInt2 { get; set; }

    public int? MiscInt3 { get; set; }

    public int? MiscInt4 { get; set; }

    public int? MiscInt5 { get; set; }

    public int? MiscInt6 { get; set; }

    public int? MiscInt7 { get; set; }

    public bool IsRanked { get; set; }

    public bool IsHuntTrain { get; set; }

    public string? HuntLabel { get; set; }

    public bool IsFateFarm { get; set; }

    public bool IsZoneVisit { get; set; }

    public bool IsInteraction { get; set; }

    public int? Ward { get; set; }

    public uint? WorldId { get; set; }

    public long? SessionStarted { get; set; }

    public string? PartyFinderMessage { get; set; }

    public int? PartyFinderObjective { get; set; }

    public int? PartyFinderTags { get; set; }

    public long? PartyFinderListingId { get; set; }

    public uint? RouletteId { get; set; }

    public long Created { get; set; }

    public long Updated { get; set; }

    [Write(false)] public bool SaveEncounter { get; set; }

    [Write(false)] public bool SavePlayers { get; set; }

    [Write(false)] public bool RecordsDeaths { get; set; }

    [Write(false)] public bool IsCompleted { get; set; }

    [Write(false)] public bool WasResumed { get; set; }

    [Write(false)] public HashSet<ulong> QueuedWithContentIds { get; set; } = [];

    [Write(false)] public bool IsFieldOp { get; set; }

    [Write(false)] public bool IsDeepDungeon { get; set; }

    [Write(false)] public bool HasEvents => this.IsFieldOp ||
                                            this.IsDeepDungeon;

    [Write(false)] public List<int> DefaultCategoryIds { get; set; } = [];

    [Write(false)] public GroupSource DefaultGroupSource { get; set; } = GroupSource.Manual;

    #endregion
}
