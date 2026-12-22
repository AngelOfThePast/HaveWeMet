using System.Collections.Generic;

namespace HaveWeMet;

public static class FreeCompanyMembership
{
    #region Methods

    public static KeyValuePair<FreeCompanyState, string> CheckFreeCompany(string tag, bool is_in_content)
    {
        return DetermineFCState(tag, is_in_content);
    }

    public static KeyValuePair<FreeCompanyState, string> CheckFreeCompany(string tag, KeyValuePair<FreeCompanyState, string> previous_state, bool is_in_content)
    {
        return is_in_content ? previous_state : DetermineFCState(tag, is_in_content);
    }

    private static KeyValuePair<FreeCompanyState, string> DetermineFCState(string tag, bool is_in_content)
    {
        Plugin.PluginLog.Verbose($"Entering FreeCompanyMembership.DetermineFCState(): {tag}, {is_in_content}");
        if (is_in_content)
        {
            return new KeyValuePair<FreeCompanyState, string>(FreeCompanyState.Unknown, tag);
        }

        var state = string.IsNullOrEmpty(tag) ? FreeCompanyState.NotInFC : FreeCompanyState.InFC;
        return new KeyValuePair<FreeCompanyState, string>(state, tag);
    }

    #endregion
}
