using System.Collections.Generic;
using System.Linq;
using FFXIVClientStructs.FFXIV.Client.UI.Info;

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
