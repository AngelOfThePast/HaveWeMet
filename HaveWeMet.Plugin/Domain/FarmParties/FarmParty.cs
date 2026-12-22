using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet;

public sealed record FarmRun(int EncounterId, uint TerritoryId, long Created, long Ended, bool Cleared);

public sealed record FarmParty(IReadOnlyList<FarmRun> Runs, bool IsFromPartyFinder)
{
    #region Fields

    private const string FarmName = "Farm Party";
    private const string FocusedName = "Focused";
    private const string UnrealPairName = "Tell/Retell";
    private const int UnrealPairSize = 2;

    #endregion

    #region Properties

    public int Id => this.Runs[0].EncounterId;

    public FarmRun First => this.Runs[0];

    public FarmRun Latest => this.Runs[^1];

    public uint TerritoryId => this.Latest.TerritoryId;

    public bool SpansDuties => this.Runs.Any(r => r.TerritoryId != this.TerritoryId);

    public int Clears => this.Runs.Count(r => r.Cleared);

    public bool IsFocused => !this.IsFromPartyFinder &&
                             !this.IsUnrealPair;

    private bool IsUnrealPair =>
        this.Runs.Count == UnrealPairSize &&
        this.Clears == UnrealPairSize &&
        DutyCategories.Of(this.TerritoryId) == HaveWeMet.DutyCategory.UnrealTrial;

    public string Name => this.IsFocused ? FocusedName : this.IsUnrealPair ? UnrealPairName : FarmName;

    #endregion

    #region Methods

    public bool Contains(int encounter_id)
    {
        return this.Runs.Any(r => r.EncounterId == encounter_id);
    }

    public string NameWithCount(int run_count)
    {
        return this.IsUnrealPair ? this.Name : $"{this.Name} x{run_count}";
    }

    #endregion
}
