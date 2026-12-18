using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.SubKinds;
using FFXIVClientStructs.FFXIV.Client.UI.Info;
using HaveWeMet.Data;

namespace HaveWeMet.Domain;

public sealed record SocialCircle(HashSet<ulong> FriendIds, string FreeCompanyTag, uint HomeWorldId)
{
    #region Methods

    public bool Includes(PlayerData player) =>
        FriendIds.Contains(player.ContentId) || IsFreeCompanyMate(player);

    private bool IsFreeCompanyMate(PlayerData player) =>
        FreeCompanyTag.Length > 0 && player.CompanyTag == FreeCompanyTag && player.HomeWorld == HomeWorldId;

    public static unsafe SocialCircle Read(IPlayerCharacter? you)
    {
        var friendIds = new HashSet<ulong>();
        var friendList = InfoProxyFriendList.Instance();
        if (friendList != null)
        {
            foreach (var friend in friendList->CharDataSpan)
            {
                friendIds.Add(friend.ContentId);
            }
        }

        return new SocialCircle(friendIds, you?.CompanyTag.TextValue ?? string.Empty, you?.HomeWorld.RowId ?? 0);
    }

    #endregion
}
