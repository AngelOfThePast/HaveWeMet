using System.Collections.Generic;
using System.Numerics;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public readonly record struct FieldOpEvent(EncounterEventType Type, uint GameId, Vector3 Center, float Radius)
{
    public bool IsPresent(Vector3 position) => Vector3.Distance(position, Center) <= Radius;
}

public sealed record FieldOpFrame(FieldOpEvent? Event, HashSet<ulong> PartyContentIds);
