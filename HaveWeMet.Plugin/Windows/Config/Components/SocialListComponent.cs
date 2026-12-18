using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Interface;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Components;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;

namespace HaveWeMet;

public class SocialListComponent : ConfigViewComponent
{
    #region Fields

    private const int MaxLinkShells = 8;
    private const string TrackPlayersLabel = "Track players in this list";
    private const string SyncGroupLabel = "Create a group from this list";
    private const string SyncGroupHelp = "Creates a group that always holds exactly the players in this list. You can't add or remove its players by hand. Turning this off deletes the group.";
    private const string SyncedGroupFormat = "Group: {0}";
    private const string UnsyncPrompt = "This will delete the group. Continue?";
    private const string DeleteGroupLabel = "Delete group";
    private const string CharacterRowLabel = "Showing social list settings for";
    private const string CharacterRowHelp = "The character whose friend list, free company and linkshells you are looking at. Each of your characters has its own lists.";
    private const string ForgetTooltip = "Forget this character and remove all the players from its lists";
    private const string ForgetPrompt = "Forget this character and its lists?";
    private const string ForgetLabel = "Forget";
    private const string CancelLabel = "Cancel";
    private readonly PillTabs Tabs = new("SocialListTabs");
    private readonly DefaultGroupsRow DefaultGroups = new();
    private LocalPlayer? Player;
    private List<LocalPlayer> Players = [];
    private List<string> PlayerNames = [];
    private int SelectedPlayerIndex;
    private List<Helper.CheckOption> GroupOptions = [];
    private List<string> DataCenterNames = [];
    private List<SocialList> SocialLists = [];
    private int SelectedDataCenterIndex;
    private uint SelectedDataCenterId;
    private int LastPlayerCount;
    private Tuple<ActionRequest, SocialList>? SocialListToUnsync;
    private Tuple<ActionRequest, LocalPlayer>? LocalPlayerToRemove;

    #endregion

    #region Methods

    public override void Draw()
    {
        this.LoadCharacters();
        if (this.Players.Count == 0)
        {
            Helper.TextColored(ImGuiColors.DalamudYellow, Language.NoLocalPlayers);
            return;
        }

        if (this.Player == null)
        {
            return;
        }

        this.Initialize();
        using (var content = ImRaii.Child("###SocialListContent", new Vector2(-1, -Helper.FooterHeight * ImGuiHelpers.GlobalScale), false))
        {
            if (content.Success)
            {
                ImGuiHelpers.ScaledDummy(3f);
                this.Tabs.Draw(
                [
                    new PillTab(Language.FlBlFc, () => this.DrawSocialListTab(Language.FlBlFc, SocialListType.FriendList, SocialListType.BlackList, SocialListType.FreeCompany)),
                    new PillTab(Language.LS, () => this.DrawSocialListTab(Language.LS, SocialListType.LinkShell)),
                    new PillTab(Language.CWLS, () => this.DrawSocialListTab(Language.CWLS, SocialListType.CrossWorldLinkShell)),
                ]);
            }
        }

        this.DrawCharacterFooter();
    }

    private void Initialize()
    {
        this.SocialLists = SocialListService.GetSocialLists(this.Player!.ContentId);
        this.GroupOptions = ServiceContext.CategoryService.GetCategories()
            .Select(c => new Helper.CheckOption(c.Id, c.Name))
            .ToList();
        this.DataCenterNames = Sheets.PhysicalDataCenters.Select(x => x.Value.Name)
                                                         .OrderBy(x => x)
                                                         .ToList();
        if (this.SelectedDataCenterId == 0)
        {
            this.SelectedDataCenterId = Sheets.GetPhysicalDataCenterKey(LocalPlayerService.GetLocalPlayerDataCenter());
            if (this.SelectedDataCenterId == 0 ||
                !Sheets.PhysicalDataCenters.TryGetValue(this.SelectedDataCenterId, out var physicalDataCenter))
            {
                return;
            }

            this.SelectedDataCenterIndex = this.DataCenterNames.IndexOf(physicalDataCenter.Name);
        }
    }

    private void LoadCharacters()
    {
        this.Players = LocalPlayerService.GetLocalPlayers();
        this.PlayerNames = LocalPlayerService.GetLocalPlayerNames();
        if (this.Players.Count == 0)
        {
            this.Player = null;
            return;
        }

        if (this.LastPlayerCount != this.Players.Count)
        {
            this.SelectedPlayerIndex = 0;
            this.LastPlayerCount = this.Players.Count;
        }

        this.SelectedPlayerIndex = Math.Clamp(this.SelectedPlayerIndex, 0, this.Players.Count - 1);
        this.Player = this.Players[this.SelectedPlayerIndex];
    }

    private void DrawCharacterFooter()
    {
        using var row = Helper.BeginSettingRow(CharacterRowLabel, "###SocialListCharacterRow", CharacterRowHelp);
        if (this.LocalPlayerToRemove != null)
        {
            this.DrawForgetConfirmation();
            return;
        }

        Helper.Combo("##SelectPlayer", ref this.SelectedPlayerIndex, this.PlayerNames, 220, false, false);
        ImGui.SameLine();
        if (GlassControls.IconButton(FontAwesomeIcon.Trash, ButtonStyle.Default, ButtonSize.Regular, ForgetTooltip) &&
            this.Player != null)
        {
            this.LocalPlayerToRemove = new Tuple<ActionRequest, LocalPlayer>(ActionRequest.Pending, this.Player);
        }
    }

    private void DrawForgetConfirmation()
    {
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(ForgetPrompt);
        ImGui.SameLine();
        if (GlassControls.Button(CancelLabel))
        {
            this.LocalPlayerToRemove = null;
        }

        ImGui.SameLine();
        if (!GlassControls.Button(ForgetLabel) ||
            this.LocalPlayerToRemove == null)
        {
            return;
        }

        LocalPlayerService.DeleteLocalPlayer(this.LocalPlayerToRemove.Item2);
        this.LocalPlayerToRemove = null;
        this.Player = null;
    }

    private static string AddPlayersHelp(SocialList social_list)
    {
        return social_list.ListType switch
        {
            SocialListType.FriendList => "Adds players from your friend list to Have We Met? every time you log in, and whenever you open your friend list.",
            SocialListType.BlackList => "Adds players from your blacklist to Have We Met? every time you log in, and whenever you open your blacklist.",
            SocialListType.FreeCompany => "Adds your free company members to Have We Met? whenever you open the Free Company window. For a large company, open all three pages in the bottom right so everyone loads.",
            SocialListType.LinkShell => "Adds the members of this linkshell to Have We Met? whenever you open the linkshell window.",
            SocialListType.CrossWorldLinkShell => "Adds the members of this cross-world linkshell to Have We Met? whenever you open the cross-world linkshell window.",
            _ => Language.SocialListAddPlayersHelpText,
        };
    }

    private void DrawSocialListTab(string tab_key, params SocialListType[] social_list_types)
    {
        if (this.Player == null ||
            this.Players.Count == 0)
        {
            return;
        }

        using var child = ImRaii.Child($"###{tab_key}_Child");
        if (!child.Success)
        {
            return;
        }

        ImGuiHelpers.ScaledDummy(1f);
        this.DrawDataCenterSelection(social_list_types);

        if (social_list_types.Any(x => x is SocialListType.LinkShell or SocialListType.CrossWorldLinkShell))
        {
            this.DrawLinkShells(social_list_types);
        }
        else
        {
            this.DrawOtherSocialLists(social_list_types);
        }
    }

    private void DrawLinkShells(SocialListType[] social_list_types)
    {
        for (var i = 1; i <= MaxLinkShells; i++)
        {
            foreach (var type in social_list_types.Where(t => t is SocialListType.LinkShell or SocialListType.CrossWorldLinkShell))
            {
                var socialList = this.GetSocialList(type, i);
                if (socialList == null)
                {
                    continue;
                }

                this.DrawSocialList(socialList);
            }
        }
    }

    private void DrawOtherSocialLists(IEnumerable<SocialListType> social_list_types)
    {
        foreach (var type in social_list_types)
        {
            var socialList = this.GetSocialList(type);
            if (socialList == null)
            {
                continue;
            }

            this.DrawSocialList(socialList);
        }
    }

    private SocialList? GetSocialList(SocialListType type, int list_number = -1)
    {
        if (this.Player == null)
        {
            return null;
        }

        var match = this.SocialLists.FirstOrDefault(x => x.ListType == type &&
                                                         x.ContentId == this.Player.ContentId &&
                                                         (list_number == -1 ||
                                                          x.ListNumber == list_number) &&
                                                         (type != SocialListType.CrossWorldLinkShell ||
                                                          x.DataCenterId == this.SelectedDataCenterId));
        if (match != null)
        {
            return match;
        }

        var legacyMatch = this.FindLegacyCrossWorldLinkShell(type, list_number);
        if (legacyMatch != null)
        {
            return legacyMatch;
        }

        var newSocialList = new SocialList
        {
            ContentId = this.Player.ContentId,
            ListType = type,
            ListNumber = list_number != -1 ? (ushort)list_number : (ushort)0,
            DataCenterId = type == SocialListType.CrossWorldLinkShell ? this.SelectedDataCenterId : 0
        };

        if (newSocialList.Id == 0)
        {
            this.SocialLists.Add(newSocialList);
        }

        return newSocialList;
    }

    private SocialList? FindLegacyCrossWorldLinkShell(SocialListType type, int list_number)
    {
        if (this.Player == null ||
            type != SocialListType.CrossWorldLinkShell)
        {
            return null;
        }

        var legacy = this.SocialLists.FirstOrDefault(x => x.ListType == type &&
                                                          x.ContentId == this.Player.ContentId &&
                                                          x.ListNumber == list_number &&
                                                          x.DataCenterId < Sheets.PhysicalDataCenterKeyBase &&
                                                          Sheets.GetPhysicalDataCenterKey(x.DataCenterId) == this.SelectedDataCenterId);
        if (legacy == null)
        {
            return null;
        }

        legacy.DataCenterId = this.SelectedDataCenterId;
        legacy.Id = SocialListService.AddOrUpdateSocialList(legacy);
        return legacy;
    }

    private void DrawDataCenterSelection(IEnumerable<SocialListType> social_list_types)
    {
        if (social_list_types.Contains(SocialListType.CrossWorldLinkShell))
        {
            if (Helper.Combo("##DataCenter", ref this.SelectedDataCenterIndex, this.DataCenterNames, 140, false, false))
            {
                var dataCenterName = this.DataCenterNames.ElementAt(this.SelectedDataCenterIndex);
                this.SelectedDataCenterId = Sheets.PhysicalDataCenters.FirstOrDefault(x => x.Value.Name == dataCenterName)
                                                                      .Key;
            }
            ImGuiHelpers.ScaledDummy(1f);
        }
    }

    private void DrawSocialList(SocialList social_list)
    {
        var listName = SocialListService.GetSocialListName(social_list.ListType, social_list.ListNumber);
        using var section = SettingsSection.Begin(listName);
        var addPlayers = social_list.AddPlayers;
        if (Helper.Checkbox(TrackPlayersLabel, listName, ref addPlayers, help: AddPlayersHelp(social_list)))
        {
            social_list.AddPlayers = addPlayers;
            social_list.Id = SocialListService.AddOrUpdateSocialList(social_list);
        }

        var syncWithCategory = social_list.SyncWithCategory;
        if (Helper.Checkbox(SyncGroupLabel, listName, ref syncWithCategory, help: SyncGroupHelp))
        {
            if (syncWithCategory)
            {
                social_list.SyncWithCategory = syncWithCategory;
                social_list.Id = SocialListService.AddOrUpdateSocialList(social_list);
            }
            else
            {
                this.SocialListToUnsync = new Tuple<ActionRequest, SocialList>(ActionRequest.Pending, social_list);
            }
        }

        this.DrawSyncConfirmation(social_list);
        this.DrawSyncedGroupName(social_list);

        this.DrawDefaultGroups(social_list, listName);
    }

    private void DrawDefaultGroups(SocialList social_list, string list_name)
    {
        using var listScope = ImRaii.PushId(list_name);
        var source = GroupSource.SocialListDefault(social_list.Id);
        this.DefaultGroups.Draw(this.GroupOptions, social_list.DefaultCategoryIds, source, Language.SocialListDefaultCategoryHelpText, () => social_list.Id = SocialListService.AddOrUpdateSocialList(social_list));
    }

    private void DrawSyncedGroupName(SocialList social_list)
    {
        if (!social_list.SyncWithCategory ||
            this.SocialListToUnsync != null)
        {
            return;
        }

        var groupName = ServiceContext.CategoryService.GetSyncedCategory(social_list.Id)?.Name;
        if (!string.IsNullOrEmpty(groupName))
        {
            ImGui.TextDisabled(string.Format(SyncedGroupFormat, groupName));
        }
    }

    private void DrawSyncConfirmation(SocialList social_list)
    {
        if (this.SocialListToUnsync == null ||
            this.SocialListToUnsync.Item2.Id != social_list.Id)
        {
            return;
        }

        ImGui.AlignTextToFramePadding();
        Helper.TextColored(ImGuiColors.DalamudYellow, UnsyncPrompt);
        ImGui.SameLine();
        if (GlassControls.Button($"{Language.Cancel}##Unsync{social_list.Id}"))
        {
            this.SocialListToUnsync = null;
        }

        if (this.SocialListToUnsync == null)
        {
            return;
        }

        ImGui.SameLine();
        if (!GlassControls.Button($"{DeleteGroupLabel}##Unsync{social_list.Id}"))
        {
            return;
        }

        social_list.SyncWithCategory = false;
        social_list.Id = SocialListService.AddOrUpdateSocialList(social_list);
        SocialListService.DeleteSyncedCategory(social_list.Id);
        this.SocialListToUnsync = null;
    }

    #endregion
}
