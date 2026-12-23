using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Interface;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;

namespace HaveWeMet;

public class SocialListSettingsPage : SettingsScreenBase
{
    #region Fields

    private const int MaxLinkShells = 8;
    private const int NoListNumber = 0;
    private int SelectedCharacterIndex;
    private int SelectedDataCenterIndex;

    #endregion

    #region Properties

    private TabSelector Tabs { get; } = new("SocialListTabs");
    private DefaultGroupsRow DefaultGroups { get; } = new();
    private LocalPlayer? SelectedCharacter { get; set; }
    private List<LocalPlayer> Characters { get; set; } = [];
    private List<string> CharacterNames { get; set; } = [];
    private List<DropdownOption> GroupOptions { get; set; } = [];
    private List<string> DataCenterNames { get; set; } = [];
    private List<SocialList> SocialLists { get; set; } = [];
    private uint SelectedDataCenterId { get; set; }
    private int LastCharacterCount { get; set; }
    private SocialList? ListToUnsync { get; set; }
    private LocalPlayer? CharacterToForget { get; set; }

    #endregion

    #region Drawing

    public override void Draw()
    {
        this.LoadCharacters();
        if (this.Characters.Count == 0)
        {
            PanelText.Colored(ImGuiColors.DalamudYellow, Language.NoLocalPlayers);
            return;
        }

        if (this.SelectedCharacter == null)
        {
            return;
        }

        this.LoadLists();
        using (var content = ImRaii.Child("###SocialListContent", new Vector2(-1, -FooterButton.FooterHeight * ImGuiHelpers.GlobalScale), false))
        {
            if (content.Success)
            {
                ImGuiHelpers.ScaledDummy(3f);
                this.Tabs.Draw(
                [
                    new TabOption(Language.FlBlFc, () => this.DrawSocialListTab(Language.FlBlFc, SocialListType.FriendList, SocialListType.BlackList, SocialListType.FreeCompany)),
                    new TabOption(Language.LS, () => this.DrawSocialListTab(Language.LS, SocialListType.LinkShell)),
                    new TabOption(Language.CWLS, () => this.DrawSocialListTab(Language.CWLS, SocialListType.CrossWorldLinkShell)),
                ]);
            }
        }

        this.DrawCharacterRow();
    }

    private void DrawSocialListTab(string tab_key, params SocialListType[] social_list_types)
    {
        using var child = ImRaii.Child($"###{tab_key}_Child");
        if (!child.Success)
        {
            return;
        }

        ImGuiHelpers.ScaledDummy(1f);
        if (social_list_types.Contains(SocialListType.CrossWorldLinkShell))
        {
            this.DrawDataCenterPicker();
        }

        var listNumbers = social_list_types.Any(IsLinkshell) ? Enumerable.Range(1, MaxLinkShells) : [NoListNumber];
        foreach (var listNumber in listNumbers)
        {
            foreach (var type in social_list_types)
            {
                this.DrawSocialList(this.GetSocialList(type, listNumber));
            }
        }
    }

    private void DrawDataCenterPicker()
    {
        if (Dropdown.Draw("##DataCenter", ref this.SelectedDataCenterIndex, this.DataCenterNames, 140))
        {
            var dataCenterName = this.DataCenterNames[this.SelectedDataCenterIndex];
            this.SelectedDataCenterId = Sheets.PhysicalDataCenterLookup.FirstOrDefault(d => d.Value.Name == dataCenterName)
                                                                       .Key;
        }

        ImGuiHelpers.ScaledDummy(1f);
    }

    private void DrawSocialList(SocialList social_list)
    {
        var listName = SocialListService.GetSocialListName(social_list.ListType, social_list.ListNumber);
        using var section = SettingsSection.Begin(listName);
        var addPlayers = social_list.AddPlayers;
        if (SettingControls.ToggleRow(Language.TrackListPlayers, ref addPlayers, listName, AddPlayersHelp(social_list)))
        {
            social_list.AddPlayers = addPlayers;
            social_list.Id = SocialListService.AddOrUpdateSocialList(social_list);
        }

        var syncWithGroup = social_list.SyncWithGroup;
        if (SettingControls.ToggleRow(Language.CreateGroupFromList, ref syncWithGroup, listName, Language.CreateGroupFromListHelp))
        {
            if (syncWithGroup)
            {
                social_list.SyncWithGroup = syncWithGroup;
                social_list.Id = SocialListService.AddOrUpdateSocialList(social_list);
            }
            else
            {
                this.ListToUnsync = social_list;
            }
        }

        if (this.ListToUnsync != null && this.ListToUnsync.Id == social_list.Id)
        {
            this.DrawSyncConfirmation(social_list);
        }
        else if (social_list.SyncWithGroup)
        {
            var groupName = ServiceContext.GroupService.GetSyncedGroup(social_list.Id)?.Name;
            if (!string.IsNullOrEmpty(groupName))
            {
                ImGui.TextDisabled(string.Format(Language.SyncedGroup, groupName));
            }
        }

        using var listScope = ImRaii.PushId(listName);
        var source = GroupSource.SocialListDefault(social_list.Id);
        this.DefaultGroups.Draw(this.GroupOptions, social_list.DefaultGroupIds, source, Language.SocialListDefaultGroupHelpText, () => social_list.Id = SocialListService.AddOrUpdateSocialList(social_list));
    }

    private static string AddPlayersHelp(SocialList social_list)
    {
        return social_list.ListType switch
        {
            SocialListType.FriendList => Language.AddFriendsHelp,
            SocialListType.BlackList => Language.AddBlacklistHelp,
            SocialListType.FreeCompany => Language.AddFreeCompanyHelp,
            SocialListType.LinkShell => Language.AddLinkshellHelp,
            SocialListType.CrossWorldLinkShell => Language.AddCrossWorldLinkshellHelp,
            _ => Language.SocialListAddPlayersHelpText,
        };
    }

    private void DrawSyncConfirmation(SocialList social_list)
    {
        ImGui.AlignTextToFramePadding();
        PanelText.Colored(ImGuiColors.DalamudYellow, Language.DeleteSyncedGroupQuestion);
        ImGui.SameLine();
        if (GlassControls.Button($"{Language.Cancel}##Unsync{social_list.Id}"))
        {
            this.ListToUnsync = null;
        }

        ImGui.SameLine();
        if (GlassControls.Button($"{Language.DeleteGroup}##Unsync{social_list.Id}"))
        {
            social_list.SyncWithGroup = false;
            social_list.Id = SocialListService.AddOrUpdateSocialList(social_list);
            SocialListService.DeleteSyncedGroup(social_list.Id);
            this.ListToUnsync = null;
        }
    }

    private void DrawCharacterRow()
    {
        using var rowScope = SettingRow.Begin(Language.SocialListCharacter, "###SocialListCharacterRow", Language.SocialListCharacterHelp);
        if (this.CharacterToForget != null)
        {
            this.DrawForgetQuestion(this.CharacterToForget);
            return;
        }

        Dropdown.Draw("##SelectPlayer", ref this.SelectedCharacterIndex, this.CharacterNames, 220);
        ImGui.SameLine();
        if (GlassControls.IconButton(FontAwesomeIcon.Trash, ButtonStyle.Default, ButtonSize.Regular, Language.ForgetCharacterTooltip))
        {
            this.CharacterToForget = this.SelectedCharacter;
        }
    }

    private void DrawForgetQuestion(LocalPlayer character)
    {
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(Language.ForgetCharacterQuestion);
        ImGui.SameLine();
        if (GlassControls.Button(Language.Cancel))
        {
            this.CharacterToForget = null;
        }

        ImGui.SameLine();
        if (GlassControls.Button(Language.Forget))
        {
            LocalPlayerService.DeleteLocalPlayer(character);
            this.CharacterToForget = null;
            this.SelectedCharacter = null;
        }
    }

    #endregion

    #region Loading

    private void LoadLists()
    {
        this.SocialLists = SocialListService.GetSocialLists(this.SelectedCharacter!.ContentId);
        this.GroupOptions = ServiceContext.GroupService.GetGroups()
                                                      .Select(g => new DropdownOption(g.Id, g.Name))
                                                      .ToList();
        this.DataCenterNames = Sheets.PhysicalDataCenterLookup.Select(d => d.Value.Name)
                                                              .OrderBy(n => n)
                                                              .ToList();
        if (this.SelectedDataCenterId == 0)
        {
            this.SelectedDataCenterId = Sheets.GetPhysicalDataCenterKey(LocalPlayerService.GetLocalPlayerDataCenter());
            if (this.SelectedDataCenterId != 0 && Sheets.PhysicalDataCenterLookup.TryGetValue(this.SelectedDataCenterId, out var physicalDataCenter))
            {
                this.SelectedDataCenterIndex = this.DataCenterNames.IndexOf(physicalDataCenter.Name);
            }
        }
    }

    private void LoadCharacters()
    {
        this.Characters = LocalPlayerService.GetLocalPlayers();
        this.CharacterNames = LocalPlayerService.GetLocalPlayerNames();
        if (this.Characters.Count == 0)
        {
            this.SelectedCharacter = null;
            return;
        }

        if (this.LastCharacterCount != this.Characters.Count)
        {
            this.SelectedCharacterIndex = 0;
            this.LastCharacterCount = this.Characters.Count;
        }

        this.SelectedCharacterIndex = Math.Clamp(this.SelectedCharacterIndex, 0, this.Characters.Count - 1);
        this.SelectedCharacter = this.Characters[this.SelectedCharacterIndex];
    }

    private SocialList GetSocialList(SocialListType type, int list_number)
    {
        var contentId = this.SelectedCharacter!.ContentId;
        var isCrossWorld = type == SocialListType.CrossWorldLinkShell;
        var savedList = this.SocialLists.FirstOrDefault(l => l.ListType == type && l.ContentId == contentId && l.ListNumber == list_number && (!isCrossWorld || l.DataCenterId == this.SelectedDataCenterId));
        return savedList ?? this.FindLegacyCrossWorldLinkShell(type, list_number) ?? new SocialList
        {
            ContentId = contentId,
            ListType = type,
            ListNumber = (ushort)list_number,
            DataCenterId = isCrossWorld ? this.SelectedDataCenterId : 0,
        };
    }

    private SocialList? FindLegacyCrossWorldLinkShell(SocialListType type, int list_number)
    {
        if (type != SocialListType.CrossWorldLinkShell)
        {
            return null;
        }

        var legacy = this.SocialLists.FirstOrDefault(l => l.ListType == type &&
                                                          l.ContentId == this.SelectedCharacter!.ContentId &&
                                                          l.ListNumber == list_number &&
                                                          l.DataCenterId < Sheets.PhysicalDataCenterKeyBase &&
                                                          Sheets.GetPhysicalDataCenterKey(l.DataCenterId) == this.SelectedDataCenterId);
        if (legacy != null)
        {
            legacy.DataCenterId = this.SelectedDataCenterId;
            legacy.Id = SocialListService.AddOrUpdateSocialList(legacy);
        }

        return legacy;
    }

    #endregion

    #region Helpers

    private static bool IsLinkshell(SocialListType type)
    {
        return type == SocialListType.LinkShell || type == SocialListType.CrossWorldLinkShell;
    }

    #endregion
}
