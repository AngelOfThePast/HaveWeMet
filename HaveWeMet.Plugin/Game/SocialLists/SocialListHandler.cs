using System;
using System.Collections.Generic;
using System.Data;
using System.Linq;
using Dalamud.Hooking;
using Dalamud.Memory;
using FFXIVClientStructs.FFXIV.Client.UI.Agent;
using FFXIVClientStructs.FFXIV.Client.UI.Info;
using FFXIVClientStructs.FFXIV.Component.GUI;

namespace HaveWeMet;

public unsafe class SocialListHandler
{
    #region Fields

    private const int BlackListStringArray = 14;
    private const int BlackListWorldStartIndex = 200;
    private const uint UnableToRetrieveAddonId = 964;
    private const int MembersPerPage = 200;
    private const int MaxFreeCompanyPages = 3;
    private const int FreeCompanyMembersTab = 1;

    #endregion

    #region Properties

    private string UnableToRetrieveMessage { get; set; }
    private Hook<InfoProxyFriendList.Delegates.EndRequest>? FriendListHook { get; set; }
    private Hook<InfoProxyFreeCompanyMember.Delegates.EndRequest>? FreeCompanyHook { get; set; }
    private Hook<InfoProxyLinkshellMember.Delegates.EndRequest>? LinkShellHook { get; set; }
    private Hook<InfoProxyCrossWorldLinkshellMember.Delegates.EndRequest>? CrossWorldLinkShellHook { get; set; }
    private Hook<InfoProxyBlacklist.Delegates.EndRequest>? BlackListHook { get; set; }
    private bool IsEnabled { get; set; }

    #endregion

    #region Events

    public event Action<List<SocialListMemberData>>? FriendListReceived;
    public event Action<byte, byte, List<SocialListMemberData>>? FreeCompanyReceived;
    public event Action<byte, List<SocialListMemberData>>? LinkShellReceived;
    public event Action<byte, List<SocialListMemberData>>? CrossWorldLinkShellReceived;
    public event Action<List<SocialListMemberData>>? BlackListReceived;

    #endregion

    #region Constructors

    public SocialListHandler()
    {
        var unavailableMessage = Sheets.AddonSheet.GetRowOrDefault(UnableToRetrieveAddonId)?.Text.ExtractText();
        if (string.IsNullOrEmpty(unavailableMessage))
        {
            throw new DataException("Unable to retrieve the message for unavailable players.");
        }

        this.UnableToRetrieveMessage = unavailableMessage;

        this.FriendListHook = CreateHook<InfoProxyFriendList.Delegates.EndRequest>(&InfoProxyFriendList.Instance()->VirtualTable->EndRequest, this.OnFriendListLoaded);
        this.FreeCompanyHook = CreateHook<InfoProxyFreeCompanyMember.Delegates.EndRequest>(&InfoProxyFreeCompanyMember.Instance()->VirtualTable->EndRequest, this.OnFreeCompanyLoaded);
        this.LinkShellHook = CreateHook<InfoProxyLinkshellMember.Delegates.EndRequest>(&InfoProxyLinkshellMember.Instance()->VirtualTable->EndRequest, this.OnLinkShellLoaded);
        this.CrossWorldLinkShellHook = CreateHook<InfoProxyCrossWorldLinkshellMember.Delegates.EndRequest>(&InfoProxyCrossWorldLinkshellMember.Instance()->VirtualTable->EndRequest, this.OnCrossWorldLinkShellLoaded);
        this.BlackListHook = CreateHook<InfoProxyBlacklist.Delegates.EndRequest>(&InfoProxyBlacklist.Instance()->VirtualTable->EndRequest, this.OnBlackListLoaded);
    }

    #endregion

    #region Start and Stop

    public void Start() => this.IsEnabled = true;

    private static Hook<T> CreateHook<T>(void* table_slot, T detour) where T : Delegate
    {
        var hook = Plugin.HookManager.HookFromFunctionPointerVariable((nint)table_slot, detour);
        hook.Enable();
        return hook;
    }

    public void Dispose()
    {
        this.FriendListHook?.Dispose();
        this.FreeCompanyHook?.Dispose();
        this.LinkShellHook?.Dispose();
        this.CrossWorldLinkShellHook?.Dispose();
        this.BlackListHook?.Dispose();
    }

    #endregion

    #region Game Events

    private void OnFriendListLoaded(InfoProxyFriendList* friend_list)
    {
        this.FriendListHook?.Original(friend_list);
        this.Receive(() => this.FriendListReceived?.Invoke(ReadMembers(friend_list->InfoProxyCommonList)), "friend list");
    }

    private void OnFreeCompanyLoaded(InfoProxyFreeCompanyMember* free_company_members)
    {
        this.FreeCompanyHook?.Original(free_company_members);
        this.Receive(() => this.ReceiveFreeCompany(free_company_members), "free company");
    }

    private void ReceiveFreeCompany(InfoProxyFreeCompanyMember* free_company_members)
    {
        var freeCompany = InfoProxyFreeCompany.Instance();
        if (freeCompany == null || freeCompany->TotalMembers == 0 || freeCompany->ActiveListItemNum != FreeCompanyMembersTab)
        {
            Plugin.PluginLog.Verbose("No FC members to process.");
            return;
        }

        var freeCompanyAgent = AgentFreeCompany.Instance();
        if (freeCompanyAgent == null)
        {
            Plugin.PluginLog.Warning("Failed to get FC agent.");
            return;
        }

        var pageCount = (freeCompany->TotalMembers + MembersPerPage - 1) / MembersPerPage;
        var currentPage = freeCompanyAgent->CurrentMemberPageIndex + 1;
        if (pageCount > MaxFreeCompanyPages || currentPage > pageCount)
        {
            Plugin.PluginLog.Warning($"Invalid FC page: {currentPage} of {pageCount}");
            return;
        }

        this.FreeCompanyReceived?.Invoke((byte)pageCount, (byte)currentPage, ReadMembers(free_company_members->InfoProxyCommonList));
    }

    private void OnCrossWorldLinkShellLoaded(InfoProxyCrossWorldLinkshellMember* linkshell_members)
    {
        this.CrossWorldLinkShellHook?.Original(linkshell_members);
        this.Receive(() =>
        {
            var linkshellAgent = AgentCrossWorldLinkshell.Instance();
            var index = linkshellAgent == null ? (byte)0 : linkshellAgent->SelectedCWLSIndex;
            this.CrossWorldLinkShellReceived?.Invoke(index, ReadMembers(linkshell_members->InfoProxyCommonList));
        }, "cross-world linkshell");
    }

    private void OnLinkShellLoaded(InfoProxyLinkshellMember* linkshell_members)
    {
        this.LinkShellHook?.Original(linkshell_members);
        this.Receive(() =>
        {
            var linkshellAgent = AgentLinkshell.Instance();
            var index = linkshellAgent == null ? (byte)0 : linkshellAgent->SelectedLSIndex;
            this.LinkShellReceived?.Invoke(index, ReadMembers(linkshell_members->InfoProxyCommonList));
        }, "linkshell");
    }

    private static List<SocialListMemberData> ReadMembers(InfoProxyCommonList member_list)
    {
        var members = new List<SocialListMemberData>();
        foreach (var charaData in member_list.CharDataSpan)
        {
            var member = new SocialListMemberData
            {
                ContentId = charaData.ContentId,
                Name = charaData.NameString,
                HomeWorld = charaData.HomeWorld,
                IsUnableToRetrieve = string.IsNullOrEmpty(charaData.NameString),
            };

            if (!member.IsValid())
            {
                throw new DataException($"Invalid member: {member.Name} {member.ContentId} {member.HomeWorld}");
            }

            members.Add(member);
        }

        return members;
    }

    private void OnBlackListLoaded(InfoProxyBlacklist* black_list)
    {
        this.BlackListHook?.Original(black_list);
        this.Receive(() => this.ReceiveBlackList(black_list->BlockedCharactersCount), "blacklist");
    }

    private void ReceiveBlackList(int blocked_count)
    {
        var blackListStrings = (nint*)AtkStage.Instance()->AtkArrayDataHolder->StringArrays[BlackListStringArray]->StringArray;

        // The game counts the blocked players when you log in, but only fills in their names once you open the list.
        var isWaitingForNames = Enumerable.Range(0, blocked_count).Any(i => MemoryHelper.ReadStringNullTerminated(blackListStrings[i]).Length == 0);
        if (isWaitingForNames)
        {
            Plugin.PluginLog.Debug($"The names of {blocked_count} blacklisted players aren't loaded yet, so the blacklist was not saved.");
            return;
        }

        this.BlackListReceived?.Invoke(this.ReadBlackList(blackListStrings, blocked_count));
    }

    private List<SocialListMemberData> ReadBlackList(nint* black_list_strings, int blocked_count)
    {
        var members = new List<SocialListMemberData>();
        for (var index = 0; index < blocked_count; index++)
        {
            var worldName = MemoryHelper.ReadStringNullTerminated(black_list_strings[BlackListWorldStartIndex + index]);
            var member = new SocialListMemberData
            {
                Name = MemoryHelper.ReadStringNullTerminated(black_list_strings[index]),
                HomeWorld = (ushort)Sheets.GetWorldIdByName(worldName),
                ShouldHaveContentId = false,
            };

            if (member.IsValid())
            {
                members.Add(member);
            }
            else if (member.Name != this.UnableToRetrieveMessage)
            {
                Plugin.PluginLog.Warning($"Invalid Blacklist member: {member.Name} {member.HomeWorld}");
            }
        }

        return members;
    }

    private void Receive(Action receive_list, string list_name)
    {
        if (this.IsEnabled)
        {
            SafeAction.Run(receive_list, $"Failed to receive the {list_name}.");
        }
    }

    #endregion
}
