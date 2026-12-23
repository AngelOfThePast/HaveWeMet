using System.Collections.Generic;

namespace HaveWeMet;

public class TrackingFrame
{
    #region Properties

    public required YouThisFrame You { get; init; }

    public required List<PlayerData> Players { get; init; }

    public required HashSet<ulong> PartyIds { get; init; }

    public required EmoteFrame Emotes { get; init; }

    public FieldOpFrame? FieldOp { get; init; }

    public DeepDungeonFrame? DeepDungeon { get; init; }

    public PartyFinderListing? PartyFinder { get; init; }

    public HuntFrame? Hunt { get; init; }

    public FateFrame? Fate { get; init; }

    public VisitFrame? Visit { get; init; }

    public SocialCircle? Circle { get; init; }

    #endregion
}

public readonly record struct YouThisFrame(ulong ContentId, uint JobId, bool IsDead, uint? PhantomJobId, uint[] StatusIds);
