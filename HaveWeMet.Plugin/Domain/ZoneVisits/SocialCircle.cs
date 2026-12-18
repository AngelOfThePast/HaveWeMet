using System.Collections.Generic;
using Dalamud.Game.ClientState.Objects.SubKinds;
using FFXIVClientStructs.FFXIV.Client.UI.Info;

namespace HaveWeMet;

public sealed record SocialCircle(HashSet<ulong> FriendIds, string FreeCompanyTag, uint HomeWorldId)
{
    #region Methods

    public bool Includes(PlayerData player)
    {
        return this.FriendIds.Contains(player.ContentId) ||
               this.IsFreeCompanyMate(player);
    }

    private bool IsFreeCompanyMate(PlayerData player)
    {
        return this.FreeCompanyTag.Length > 0 &&
               player.CompanyTag == this.FreeCompanyTag &&
               player.HomeWorld == this.HomeWorldId;
    }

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
