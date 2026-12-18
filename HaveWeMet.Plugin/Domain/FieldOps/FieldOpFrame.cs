using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using HaveWeMet.Data;
using HaveWeMet.Models;

namespace HaveWeMet.Domain;

public readonly record struct FieldOpEvent(EncounterEventType Type, uint GameId, Vector3 Center, float Radius, uint[]? JoinedStatusIds = null)
{
    #region Methods

    public bool IsPresent(PlayerData player) =>
        JoinedStatusIds is { Length: > 0 } statusIds
            ? player.StatusIds.Any(statusIds.Contains)
            : Vector3.Distance(player.Position, Center) <= Radius;

    #endregion
}

public sealed record FieldOpFrame(FieldOpEvent? Event, HashSet<ulong> PartyContentIds);
