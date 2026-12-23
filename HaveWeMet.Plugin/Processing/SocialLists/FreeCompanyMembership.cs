using System.Collections.Generic;

namespace HaveWeMet;

public static class FreeCompanyMembership
{
    #region Answers

    public static KeyValuePair<FreeCompanyState, string> CheckFreeCompany(string tag, KeyValuePair<FreeCompanyState, string> previous_state, bool is_in_content)
    {
        return is_in_content ? previous_state : CheckFreeCompany(tag, false);
    }

    public static KeyValuePair<FreeCompanyState, string> CheckFreeCompany(string tag, bool is_in_content)
    {
        var state = string.IsNullOrEmpty(tag) ? FreeCompanyState.NotInFC : FreeCompanyState.InFC;
        return new KeyValuePair<FreeCompanyState, string>(is_in_content ? FreeCompanyState.Unknown : state, tag);
    }

    #endregion
}
