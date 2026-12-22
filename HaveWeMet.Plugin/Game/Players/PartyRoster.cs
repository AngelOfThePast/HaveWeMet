using System.Collections.Generic;
using System.Linq;
using Dalamud.Game.ClientState.Party;
using FFXIVClientStructs.FFXIV.Client.UI.Info;

namespace HaveWeMet;

public static class PartyRoster
{
    #region Fields

    private const ulong UnknownContentId = 0;

    #endregion

    #region Methods

    public static HashSet<ulong> ReadCurrentContentIds()
    {
        var contentIds = InfoProxyCrossRealm.IsCrossRealmParty() ? ReadCrossWorldContentIds() : ReadSameWorldContentIds();
        contentIds.Remove(UnknownContentId);
        return contentIds;
    }

    public static HashSet<ulong> ReadMembers(List<PlayerData> players)
    {
        var contentIds = ReadCurrentContentIds();
        var entityIds = Plugin.PartyList.Select(m => m.EntityId)
                                        .ToHashSet();
        contentIds.UnionWith(players.Where(p => entityIds.Contains(p.EntityId))
                                    .Select(p => p.ContentId));
        return contentIds;
    }

    public static List<PlayerData> ReadOutOfSight(List<PlayerData> in_sight, ulong your_content_id)
    {
        var inSightIds = in_sight.Select(p => p.ContentId)
                                 .ToHashSet();
        return Plugin.PartyList
            .Where(m => m.Territory.RowId == Plugin.ClientStateHandler.TerritoryType)
            .Select(ToPlayerData)
            .Where(p => p.ContentId != your_content_id &&
                        !inSightIds.Contains(p.ContentId) &&
                        p.IsValid())
            .ToList();
    }

    private static PlayerData ToPlayerData(IPartyMember member)
    {
        return new()
        {
            ContentId = (ulong)member.ContentId,
            Name = member.Name.TextValue,
            HomeWorld = member.World.RowId,
            ClassJob = member.ClassJob.RowId,
            Level = member.Level,
            EntityId = member.EntityId,
            Position = member.Position,
            IsDead = member.CurrentHP == 0,
            StatusIds = member.Statuses.Select(s => s.StatusId)
                                       .ToArray(),
            CompanyTag = string.Empty,
            IsOutOfSight = true,
        };
    }

    private static HashSet<ulong> ReadSameWorldContentIds()
    {
        return Plugin.PartyList.Select(m => m.ContentId)
                               .ToHashSet();
    }

    private static unsafe HashSet<ulong> ReadCrossWorldContentIds()
    {
        var contentIds = new HashSet<ulong>();
        var crossRealm = InfoProxyCrossRealm.Instance();
        ref var group = ref crossRealm->CrossRealmGroups[crossRealm->LocalPlayerGroupIndex];
        foreach (ref var member in group.GroupMembers[..group.GroupMemberCount])
        {
            contentIds.Add(member.ContentId);
        }

        return contentIds;
    }

    #endregion
}
