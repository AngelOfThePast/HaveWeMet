using System.Collections.Generic;

namespace HaveWeMet.Models;

public readonly record struct HuntTrainMark(uint MarkId, uint TerritoryId, float X, float Z, long Started, long Ended);

public readonly record struct HuntTeleport(uint TerritoryId, float X, float Z, long Landed, bool ByGate = false, float? FromX = null, float? FromZ = null);

public readonly record struct HuntTrainRider(int PlayerId, uint JobId, byte Level, long Started, long Ended, IReadOnlyList<uint> MarkerIds, bool InParty);

public sealed record HuntTrainRecord(uint TerritoryId, long Started, long Ended, ulong YourContentId, IReadOnlyList<uint> YourJobIds, IReadOnlyList<HuntTrainRider> Riders, IReadOnlyList<HuntTrainMark> Marks, long SessionStarted, string Label, IReadOnlyList<HuntTeleport> Teleports);
