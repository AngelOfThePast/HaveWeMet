using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.ClientState.Party;
using FFXIVClientStructs.FFXIV.Client.UI.Info;
using HaveWeMet.Data;

namespace HaveWeMet.Domain;

public static class PartyRoster
{
    private const ulong UnknownContentId = 0;

    public static HashSet<ulong> ReadCurrentContentIds()
    {
        var contentIds = InfoProxyCrossRealm.IsCrossRealmParty() ? ReadCrossWorldContentIds() : ReadSameWorldContentIds();
        contentIds.Remove(UnknownContentId);
        return contentIds;
    }

    public static List<PlayerData> ReadOutOfSight(List<PlayerData> inSight, ulong yourContentId)
    {
        var inSightIds = inSight.Select(player => player.ContentId).ToHashSet();
        return Plugin.PartyList
            .Where(member => member.Territory.RowId == Plugin.ClientStateHandler.TerritoryType)
            .Select(ToPlayerData)
            .Where(player => player.ContentId != yourContentId && !inSightIds.Contains(player.ContentId) && player.IsValid())
            .ToList();
    }

    private static PlayerData ToPlayerData(IPartyMember member) => new()
    {
        ContentId = (ulong)member.ContentId,
        Name = member.Name.TextValue,
        HomeWorld = member.World.RowId,
        ClassJob = member.ClassJob.RowId,
        Level = member.Level,
        EntityId = member.EntityId,
        Position = member.Position,
        IsDead = member.CurrentHP == 0,
        StatusIds = member.Statuses.Select(status => status.StatusId).ToArray(),
        CompanyTag = string.Empty,
        IsOutOfSight = true,
    };

    private static HashSet<ulong> ReadSameWorldContentIds() =>
        Plugin.PartyList.Select(member => member.ContentId).ToHashSet();

    private static unsafe HashSet<ulong> ReadCrossWorldContentIds()
    {
        var contentIds = new HashSet<ulong>();
        ref var group = ref InfoProxyCrossRealm.Instance()->CrossRealmGroups[0];
        foreach (ref var member in group.GroupMembers[..group.GroupMemberCount])
            contentIds.Add(member.ContentId);

        return contentIds;
    }
}
