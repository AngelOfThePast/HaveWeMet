using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public sealed record RunGroup(IReadOnlyList<GroupedRun> Runs, bool IsFromPartyFinder)
{
    #region Fields

    private const int UnrealPairSize = 2;

    #endregion

    #region Properties

    public int Id => this.Runs[0].EncounterId;

    public GroupedRun First => this.Runs[0];

    public GroupedRun Latest => this.Runs[^1];

    public uint TerritoryId => this.Latest.TerritoryId;

    public bool SpansDuties => this.Runs.Any(r => r.TerritoryId != this.TerritoryId);

    public int Clears => this.Runs.Count(r => r.Cleared);

    public bool IsFocused => !this.IsFromPartyFinder && !this.IsUnrealPair;

    private bool IsUnrealPair => this.Runs.Count == UnrealPairSize && this.Clears == UnrealPairSize && DutyCategories.Of(this.TerritoryId) == DutyCategory.UnrealTrial;

    private string PartyFinderName => this.IsUnrealPair ? Language.TellRetellRunGroup : Language.FarmPartyRunGroup;
    public string Name => this.IsFocused ? Language.FocusedRunGroup : this.PartyFinderName;

    #endregion

    #region Answers

    public bool Contains(int encounter_id)
    {
        return this.Runs.Any(r => r.EncounterId == encounter_id);
    }

    public string NameWithCount(int run_count) => this.IsUnrealPair ? this.Name : string.Format(Language.RunGroupWithCount, this.Name, run_count);

    #endregion
}

public sealed record GroupedRun(int EncounterId, uint TerritoryId, long Created, long Ended, bool Cleared);
