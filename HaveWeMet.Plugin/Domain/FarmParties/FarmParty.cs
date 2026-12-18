using System.Collections.Generic;
using System.Linq;

namespace HaveWeMet.Domain;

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

    public int Id => Runs[0].EncounterId;

    public FarmRun First => Runs[0];

    public FarmRun Latest => Runs[^1];

    public uint TerritoryId => Latest.TerritoryId;

    public int Clears => Runs.Count(run => run.Cleared);

    public bool IsFocused => !IsFromPartyFinder && !IsUnrealPair;

    private bool IsUnrealPair =>
        Runs.Count == UnrealPairSize && Clears == UnrealPairSize && DutyCategories.Of(TerritoryId) == Models.DutyCategory.UnrealTrial;

    public string Name => IsFocused ? FocusedName : IsUnrealPair ? UnrealPairName : FarmName;

    #endregion

    #region Methods

    public bool Contains(int encounterId) => Runs.Any(run => run.EncounterId == encounterId);

    public string NameWithCount(int runCount) => IsUnrealPair ? Name : $"{Name} x{runCount}";

    #endregion
}
