namespace HaveWeMet;

public sealed record TreasureSummon(uint NameId, TreasureSummonKind Kind, long Seen, bool IsBeaten, bool IsDrivenOff = false);
