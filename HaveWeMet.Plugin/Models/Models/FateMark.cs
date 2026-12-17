using System.Collections.Generic;

namespace HaveWeMet.Models;

public sealed record FateMark(uint FateId, uint TerritoryId, uint WorldId, float X, float Z, long Started, long Ended, bool IsBeaten, IReadOnlyList<uint> PlayerIds);

public readonly record struct FateParticipant(int PlayerId, uint JobId, byte Level, bool InParty);

public sealed record FateRecord(FateMark Mark, ulong YourContentId, IReadOnlyList<uint> YourJobIds, IReadOnlyList<FateParticipant> Participants, long SessionStarted);
