using System;

namespace HaveWeMet;

public enum SocialListType
{
    None,
    FriendList,
    BlackList,
    FreeCompany,
    LinkShell,
    CrossWorldLinkShell,
}

public static class SocialListTypeExtensions
{
    #region Answers

    public static string ToName(this SocialListType social_list_type)
    {
        return social_list_type switch
        {
            SocialListType.None => Language.None,
            SocialListType.FriendList => Language.FriendList,
            SocialListType.BlackList => Language.BlackList,
            SocialListType.FreeCompany => Language.FreeCompany,
            SocialListType.LinkShell => Language.LinkShell,
            SocialListType.CrossWorldLinkShell => Language.CrossWorldLinkShell,
            _ => throw new ArgumentOutOfRangeException(nameof(social_list_type), social_list_type, null),
        };
    }

    public static string ToAbbreviation(this SocialListType social_list_type)
    {
        return social_list_type switch
        {
            SocialListType.None => Language.None,
            SocialListType.FriendList => Language.FriendListAbbreviation,
            SocialListType.BlackList => Language.BlackListAbbreviation,
            SocialListType.FreeCompany => Language.FreeCompanyAbbreviation,
            SocialListType.LinkShell => Language.LinkShellAbbreviation,
            SocialListType.CrossWorldLinkShell => Language.CrossWorldLinkShellAbbreviation,
            _ => throw new ArgumentOutOfRangeException(nameof(social_list_type), social_list_type, null),
        };
    }

    #endregion
}
