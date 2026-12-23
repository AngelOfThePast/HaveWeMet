using System.Collections.Generic;
using System.Linq;
using System.Numerics;

namespace HaveWeMet;

public sealed record FieldOpFrame(FieldOpEvent? Event, HashSet<ulong> PartyContentIds);

public readonly record struct FieldOpEvent(EncounterEventType Type, uint GameId, Vector3 Center, float Radius, uint[]? JoinedStatusIds = null)
{
    #region Answers

    public bool IsPresent(PlayerData player)
    {
        return this.JoinedStatusIds == null ? Vector3.Distance(player.Position, this.Center) <= this.Radius : player.StatusIds.Any(this.JoinedStatusIds.Contains);
    }

    #endregion
}
