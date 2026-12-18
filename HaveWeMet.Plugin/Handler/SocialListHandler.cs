using System;
using System.Collections.Generic;
using System.Data;
using Dalamud.Hooking;
using Dalamud.Plugin.Services;
using Dalamud.Memory;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Client.UI.Info;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace HaveWeMet;

/// <summary>
/// Provides events when data is received for social lists (e.g. Friends List).
/// </summary>
public unsafe class SocialListHandler
{
    #region Fields

    private const int BlackListStringArray = 14;
    private const int BlackListWorldStartIndex = 200;
    private static string UnableToRetrieveMessage = null!;
    private Hook<InfoProxyFriendList.Delegates.EndRequest>? InfoProxyFriendListEndRequestHook;
    private Hook<InfoProxyFreeCompanyMember.Delegates.EndRequest>? InfoProxyFreeCompanyEndRequestHook;
    private Hook<InfoProxyLinkshellMember.Delegates.EndRequest>? InfoProxyLinkShellEndRequestHook;
    private Hook<InfoProxyCrossWorldLinkshellMember.Delegates.EndRequest>? InfoProxyCrossWorldLinkShellEndRequestHook;
    private Hook<InfoProxyBlacklist.Delegates.EndRequest>? InfoProxyBlackListEndRequestHook;
    private bool IsEnabled;
    public event FriendListReceivedDelegate? OnFriendListReceived;
    public event FreeCompanyReceivedDelegate? OnFreeCompanyReceived;
    public event LinkShellReceivedDelegate? OnLinkShellReceived;
    public event CrossWorldLinkShellReceivedDelegate? OnCrossWorldLinkShellReceived;
    public event BlackListReceivedDelegate? OnBlackListReceived;

    #endregion

    #region Constructors

    /// <summary>
    /// Initializes a new instance of the <see cref="SocialListHandler" /> class.
    /// </summary>
    public SocialListHandler()
    {
        Plugin.PluginLog.Verbose("Entering SocialListHandler.Start()");
        SetupUnavailableMessage();
        this.SetupFriendList();
        this.SetupFreeCompany();
        this.SetupLinkShell();
        this.SetupCrossWorldLinkShell();
        this.SetupBlackList();
    }

    #endregion

    #region Methods

    public void Dispose()
    {
        Plugin.PluginLog.Verbose("Entering SocialListHandler.Dispose()");
        this.InfoProxyFriendListEndRequestHook?.Dispose();
        this.InfoProxyFreeCompanyEndRequestHook?.Dispose();
        this.InfoProxyLinkShellEndRequestHook?.Dispose();
        this.InfoProxyCrossWorldLinkShellEndRequestHook?.Dispose();
        this.InfoProxyBlackListEndRequestHook?.Dispose();
    }

    public void Start()
    {
        this.IsEnabled = true;
    }

    private static List<SocialListMemberData> ExtractInfoProxyMembers(InfoProxyCommonList info_proxy_common_list)
    {
        Plugin.PluginLog.Verbose($"Entering ExtractInfoProxyMembers: EntryCount: {info_proxy_common_list.EntryCount}");

        var members = new List<SocialListMemberData>();
        foreach (var charaData in info_proxy_common_list.CharDataSpan)
        {
            var member = new SocialListMemberData
            {
                ContentId = charaData.ContentId,
                Name = charaData.NameString,
                HomeWorld = charaData.HomeWorld,
            };

            if (string.IsNullOrEmpty(member.Name))
            {
                member.IsUnableToRetrieve = true;
            }

            if (!member.IsValid())
            {
                throw new DataException($"Invalid member: {member.Name} {member.ContentId} {member.HomeWorld}");
            }

            members.Add(member);
        }

        return members;
    }

    private static List<SocialListMemberData> ExtractInfoProxyBlackListMembers(InfoProxyBlacklist* info_proxy_blacklist)
    {
        Plugin.PluginLog.Verbose($"Entering ExtractInfoProxyBlackListMembers: BlockedCharactersCount: {info_proxy_blacklist->BlockedCharactersCount}");

        var members = new List<SocialListMemberData>();
        for (var i = 0; i < info_proxy_blacklist->BlockedCharactersCount; i++)
        {
            var data = (nint*)AtkStage.Instance()->AtkArrayDataHolder->StringArrays[BlackListStringArray]->StringArray;
            var worldName = MemoryHelper.ReadStringNullTerminated(data[BlackListWorldStartIndex + i]);
            var member = new SocialListMemberData
            {
                Name = MemoryHelper.ReadStringNullTerminated(data[i]),
                HomeWorld = (ushort)Sheets.GetWorldIdByName(worldName),
                ShouldHaveContentId = false,
            };

            if (member.Name.Equals(UnableToRetrieveMessage, StringComparison.Ordinal))
            {
                Plugin.PluginLog.Verbose($"Skipping Blacklist Member: {i} {worldName}");
                continue;
            }

            if (!member.IsValid())
            {
                Plugin.PluginLog.Warning($"Invalid Blacklist member: {member.Name} {member.HomeWorld}");
                continue;
            }

            members.Add(member);
        }

        return members;
    }

    private static void SetupUnavailableMessage()
    {
        var isUnavailable = Sheets.AddonSheet.GetRowOrDefault(964)?.Text.ExtractText();
        if (string.IsNullOrEmpty(isUnavailable))
        {
            throw new DataException("Unable to retrieve the message for unavailable players.");
        }

        UnableToRetrieveMessage = isUnavailable;
    }

    private static Hook<T> CreateHook<T>(void* table_slot, T detour) where T : Delegate
    {
        var hook = Plugin.HookManager.HookFromFunctionPointerVariable((nint)table_slot, detour);
        hook.Enable();
        return hook;
    }

    private void SetupFriendList()
    {
        this.InfoProxyFriendListEndRequestHook = CreateHook<InfoProxyFriendList.Delegates.EndRequest>(&InfoProxyFriendList.Instance()->VirtualTable->EndRequest, this.InfoProxyFriendListEndRequestDetour);
    }

    private void SetupFreeCompany()
    {
        this.InfoProxyFreeCompanyEndRequestHook = CreateHook<InfoProxyFreeCompanyMember.Delegates.EndRequest>(&InfoProxyFreeCompanyMember.Instance()->VirtualTable->EndRequest, this.InfoProxyFreeCompanyEndRequestDetour);
    }

    private void SetupLinkShell()
    {
        this.InfoProxyLinkShellEndRequestHook = CreateHook<InfoProxyLinkshellMember.Delegates.EndRequest>(&InfoProxyLinkshellMember.Instance()->VirtualTable->EndRequest, this.InfoProxyLinkShellEndRequestDetour);
    }

    private void SetupCrossWorldLinkShell()
    {
        this.InfoProxyCrossWorldLinkShellEndRequestHook = CreateHook<InfoProxyCrossWorldLinkshellMember.Delegates.EndRequest>(&InfoProxyCrossWorldLinkshellMember.Instance()->VirtualTable->EndRequest, this.InfoProxyCrossWorldLinkShellEndRequestDetour);
    }

    private void SetupBlackList()
    {
        this.InfoProxyBlackListEndRequestHook = CreateHook<InfoProxyBlacklist.Delegates.EndRequest>(&InfoProxyBlacklist.Instance()->VirtualTable->EndRequest, this.InfoProxyBlackListEndRequestDetour);
    }

    private void InfoProxyFriendListEndRequestDetour(InfoProxyFriendList* info_proxy_friend_list)
    {
        try
        {
            Plugin.PluginLog.Verbose("Entering InfoProxyFriendListEndRequestDetour");
            this.InfoProxyFriendListEndRequestHook?.Original(info_proxy_friend_list);
            if (!this.IsEnabled)
            {
                return;
            }

            this.OnFriendListReceived?.Invoke(ExtractInfoProxyMembers(info_proxy_friend_list->InfoProxyCommonList));
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Exception in InfoProxyFriendListEndRequestDetour");
        }
    }

    private void InfoProxyFreeCompanyEndRequestDetour(InfoProxyFreeCompanyMember* info_proxy_free_company_member)
    {
        try
        {
            Plugin.PluginLog.Verbose("Entering InfoProxyFreeCompanyEndRequestDetour");
            this.InfoProxyFreeCompanyEndRequestHook?.Original(info_proxy_free_company_member);
            if (!this.IsEnabled)
            {
                return;
            }

            var infoProxyFreeCompany = InfoProxyFreeCompany.Instance();
            if (infoProxyFreeCompany == null ||
                infoProxyFreeCompany->TotalMembers == 0 ||
                infoProxyFreeCompany->ActiveListItemNum != 1)
            {
                Plugin.PluginLog.Verbose("No FC members to process.");
                return;
            }

            var maxPage = (infoProxyFreeCompany->TotalMembers / 200) + 1;
            if (maxPage is < 1 or > 3)
            {
                Plugin.PluginLog.Warning($"Invalid FC page count: {maxPage}");
                return;
            }

            var agentFC = AgentFreeCompany.Instance();
            if (agentFC == null)
            {
                Plugin.PluginLog.Warning("Failed to get FC agent.");
                return;
            }

            var pageIndex = agentFC->CurrentMemberPageIndex;
            var currentPage = pageIndex + 1;
            if (currentPage > maxPage)
            {
                Plugin.PluginLog.Warning($"Invalid FC page: {currentPage}");
                return;
            }

            var members = ExtractInfoProxyMembers(info_proxy_free_company_member->InfoProxyCommonList);
            this.OnFreeCompanyReceived?.Invoke((byte)maxPage, (byte)currentPage, members);
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Exception in InfoProxyFreeCompanyEndRequestDetour");
        }
    }

    private void InfoProxyCrossWorldLinkShellEndRequestDetour(InfoProxyCrossWorldLinkshellMember* info_proxy_linkshell_member)
    {
        try
        {
            Plugin.PluginLog.Verbose("Entering InfoProxyCrossWorldLinkShellEndRequestDetour");
            this.InfoProxyCrossWorldLinkShellEndRequestHook?.Original(info_proxy_linkshell_member);
            if (!this.IsEnabled)
            {
                return;
            }

            var agentCrossWorldLinkShell = AgentCrossWorldLinkshell.Instance();
            var index = agentCrossWorldLinkShell != null ? agentCrossWorldLinkShell->SelectedCWLSIndex : (byte)0;
            this.OnCrossWorldLinkShellReceived?.Invoke(index, ExtractInfoProxyMembers(info_proxy_linkshell_member->InfoProxyCommonList));
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Exception in InfoProxyCrossWorldLinkShellEndRequestDetour");
        }
    }

    private void InfoProxyLinkShellEndRequestDetour(InfoProxyLinkshellMember* info_proxy_linkshell_member)
    {
        try
        {
            Plugin.PluginLog.Verbose("Entering InfoProxyLinkShellEndRequestDetour");
            this.InfoProxyLinkShellEndRequestHook?.Original(info_proxy_linkshell_member);
            if (!this.IsEnabled)
            {
                return;
            }

            var agentLinkShell = AgentLinkshell.Instance();
            var index = agentLinkShell != null ? agentLinkShell->SelectedLSIndex : (byte)0;
            this.OnLinkShellReceived?.Invoke(index, ExtractInfoProxyMembers(info_proxy_linkshell_member->InfoProxyCommonList));
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Exception in InfoProxyLinkShellEndRequestDetour");
        }
    }

    private void InfoProxyBlackListEndRequestDetour(InfoProxyBlacklist* info_proxy_blacklist)
    {
        try
        {
            Plugin.PluginLog.Verbose("Entering InfoProxyBlackListEndRequestDetour");
            this.InfoProxyBlackListEndRequestHook?.Original(info_proxy_blacklist);
            if (!this.IsEnabled)
            {
                return;
            }

            this.OnBlackListReceived?.Invoke(ExtractInfoProxyBlackListMembers(info_proxy_blacklist));
        }
        catch (Exception ex)
        {
            Plugin.PluginLog.Error(ex, "Exception in InfoProxyBlackListEndRequestDetour");
        }
    }

    #endregion

    #region Nested Classes

    public delegate void FriendListReceivedDelegate(List<SocialListMemberData> members);

    public delegate void FreeCompanyReceivedDelegate(byte page_count, byte current_page, List<SocialListMemberData> members);

    public delegate void LinkShellReceivedDelegate(byte index, List<SocialListMemberData> members);

    public delegate void CrossWorldLinkShellReceivedDelegate(byte index, List<SocialListMemberData> members);

    public delegate void BlackListReceivedDelegate(List<SocialListMemberData> members);

    #endregion
}
