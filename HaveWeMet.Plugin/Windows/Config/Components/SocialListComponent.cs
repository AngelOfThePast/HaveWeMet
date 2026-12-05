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
using HaveWeMet.Domain;
using HaveWeMet.Enums;
using HaveWeMet.Models;
using HaveWeMet.Resource;
using HaveWeMet.Windows.Components;

namespace HaveWeMet.Windows.Config.Components;

public class SocialListComponent : ConfigViewComponent
{
    private const int MaxLinkShells = 8;
    private const float FooterHeight = 44f;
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
    private LocalPlayer? Player;
    private List<LocalPlayer> Players = [];
    private List<string> PlayerNames = [];
    private int SelectedPlayerIndex;
    private List<string> CategoryNames = [];
    private List<string> DataCenterNames = [];
    private List<SocialList> SocialLists = [];
    private int SelectedDataCenterIndex;
    private uint SelectedDataCenterId;
    private int LastPlayerCount;
    private Tuple<ActionRequest, SocialList>? SocialListToUnsync;
    private Tuple<ActionRequest, LocalPlayer>? LocalPlayerToRemove;

    public override void Draw()
    {
        LoadCharacters();
        if (Players.Count == 0)
        {
            Helper.TextColored(ImGuiColors.DalamudYellow, Language.NoLocalPlayers);
            return;
        }

        if (Player == null)
            return;

        Initialize();
        using (var content = ImRaii.Child("###SocialListContent", new Vector2(-1, -FooterHeight * ImGuiHelpers.GlobalScale), false))
        {
            if (content.Success)
            {
                ImGuiHelpers.ScaledDummy(3f);
                Tabs.Draw(
                [
                    new PillTab(Language.FL_BL_FC, () => DrawSocialListTab(Language.FL_BL_FC, SocialListType.FriendList, SocialListType.BlackList, SocialListType.FreeCompany)),
                    new PillTab(Language.LS, () => DrawSocialListTab(Language.LS, SocialListType.LinkShell)),
                    new PillTab(Language.CWLS, () => DrawSocialListTab(Language.CWLS, SocialListType.CrossWorldLinkShell)),
                ]);
            }
        }

        DrawCharacterFooter();
    }

    private void Initialize()
    {
        SocialLists = SocialListService.GetSocialLists(Player!.ContentId);
        CategoryNames = ServiceContext.CategoryService.GetCategoryNames();
        DataCenterNames = Sheets.PhysicalDataCenters.Select(x => x.Value.Name).OrderBy(x => x).ToList();
        if (SelectedDataCenterId == 0)
        {
            SelectedDataCenterId = Sheets.GetPhysicalDataCenterKey(LocalPlayerService.GetLocalPlayerDataCenter());
            if (SelectedDataCenterId == 0 || !Sheets.PhysicalDataCenters.TryGetValue(SelectedDataCenterId, out var physicalDataCenter))
                return;

            SelectedDataCenterIndex = DataCenterNames.IndexOf(physicalDataCenter.Name);
        }
    }

    private void LoadCharacters()
    {
        Players = LocalPlayerService.GetLocalPlayers();
        PlayerNames = LocalPlayerService.GetLocalPlayerNames();
        if (Players.Count == 0)
        {
            Player = null;
            return;
        }

        if (LastPlayerCount != Players.Count)
        {
            SelectedPlayerIndex = 0;
            LastPlayerCount = Players.Count;
        }

        SelectedPlayerIndex = Math.Clamp(SelectedPlayerIndex, 0, Players.Count - 1);
        Player = Players[SelectedPlayerIndex];
    }

    private void DrawCharacterFooter()
    {
        using var row = Helper.BeginSettingRow(CharacterRowLabel, "###SocialListCharacterRow", CharacterRowHelp);
        if (LocalPlayerToRemove != null)
        {
            DrawForgetConfirmation();
            return;
        }

        Helper.Combo("##SelectPlayer", ref SelectedPlayerIndex, PlayerNames, 220, false, false);
        ImGui.SameLine();
        if (Gw.IconButton(FontAwesomeIcon.Trash.ToIconString(), ButtonStyle.Default, ButtonSize.Regular, ForgetTooltip) && Player != null)
            LocalPlayerToRemove = new Tuple<ActionRequest, LocalPlayer>(ActionRequest.Pending, Player);
    }

    private void DrawForgetConfirmation()
    {
        ImGui.AlignTextToFramePadding();
        ImGui.TextUnformatted(ForgetPrompt);
        ImGui.SameLine();
        if (Helper.GlassButton(CancelLabel))
            LocalPlayerToRemove = null;

        ImGui.SameLine();
        if (!Helper.GlassButton(ForgetLabel) || LocalPlayerToRemove == null)
            return;

        LocalPlayerService.DeleteLocalPlayer(LocalPlayerToRemove.Item2);
        LocalPlayerToRemove = null;
        Player = null;
    }

    private static string AddPlayersHelp(SocialList socialList) => socialList.ListType switch
    {
        SocialListType.FriendList => "Adds players from your friend list to Have We Met? every time you log in, and whenever you open your friend list.",
        SocialListType.BlackList => "Adds players from your blacklist to Have We Met? every time you log in, and whenever you open your blacklist.",
        SocialListType.FreeCompany => "Adds your free company members to Have We Met? whenever you open the Free Company window. For a large company, open all three pages in the bottom right so everyone loads.",
        SocialListType.LinkShell => "Adds the members of this linkshell to Have We Met? whenever you open the linkshell window.",
        SocialListType.CrossWorldLinkShell => "Adds the members of this cross-world linkshell to Have We Met? whenever you open the cross-world linkshell window.",
        _ => Language.SocialListAddPlayersHelpText,
    };

    private void DrawSocialListTab(string tabKey, params SocialListType[] socialListTypes)
    {
        if (Player == null || Players.Count == 0)
            return;

        using var child = ImRaii.Child($"###{tabKey}_Child");
        if (!child.Success)
            return;

        ImGuiHelpers.ScaledDummy(1f);
        DrawDataCenterSelection(socialListTypes);

        if (socialListTypes.Any(x => x is SocialListType.LinkShell or SocialListType.CrossWorldLinkShell))
            DrawLinkShells(socialListTypes);
        else
            DrawOtherSocialLists(socialListTypes);
    }

    private void DrawLinkShells(SocialListType[] socialListTypes)
    {
        for (var i = 1; i <= MaxLinkShells; i++)
        {
            foreach (var type in socialListTypes.Where(t => t is SocialListType.LinkShell or SocialListType.CrossWorldLinkShell))
            {
                var socialList = GetSocialList(type, i);
                if (socialList == null)
                    continue;

                DrawSocialList(socialList);
            }
        }
    }

    private void DrawOtherSocialLists(IEnumerable<SocialListType> socialListTypes)
    {
        foreach (var type in socialListTypes)
        {
            var socialList = GetSocialList(type);
            if (socialList == null)
                continue;

            DrawSocialList(socialList);
        }
    }

    private SocialList? GetSocialList(SocialListType type, int listNumber = -1)
    {
        if (Player == null)
            return null;

        var match = SocialLists.FirstOrDefault(x => x.ListType == type && x.ContentId == Player.ContentId &&
                                                    (listNumber == -1 || x.ListNumber == listNumber) &&
                                                    (type != SocialListType.CrossWorldLinkShell || x.DataCenterId == SelectedDataCenterId));
        if (match != null)
            return match;

        var legacyMatch = FindLegacyCrossWorldLinkShell(type, listNumber);
        if (legacyMatch != null)
            return legacyMatch;

        var newSocialList = new SocialList
        {
            ContentId = Player.ContentId,
            ListType = type,
            ListNumber = listNumber != -1 ? (ushort)listNumber : (ushort)0,
            DataCenterId = type == SocialListType.CrossWorldLinkShell ? SelectedDataCenterId : 0
        };

        if (newSocialList.Id == 0)
            SocialLists.Add(newSocialList);

        return newSocialList;
    }

    private SocialList? FindLegacyCrossWorldLinkShell(SocialListType type, int listNumber)
    {
        if (Player == null || type != SocialListType.CrossWorldLinkShell)
            return null;

        var legacy = SocialLists.FirstOrDefault(x => x.ListType == type && x.ContentId == Player.ContentId && x.ListNumber == listNumber &&
                                                     x.DataCenterId < Sheets.PhysicalDataCenterKeyBase &&
                                                     Sheets.GetPhysicalDataCenterKey(x.DataCenterId) == SelectedDataCenterId);
        if (legacy == null)
            return null;

        legacy.DataCenterId = SelectedDataCenterId;
        legacy.Id = SocialListService.AddOrUpdateSocialList(legacy);
        return legacy;
    }

    private void DrawDataCenterSelection(IEnumerable<SocialListType> socialListTypes)
    {
        if (socialListTypes.Contains(SocialListType.CrossWorldLinkShell))
        {
            if (Helper.Combo("##DataCenter", ref SelectedDataCenterIndex, DataCenterNames, 140, false, false))
            {
                var dataCenterName = DataCenterNames.ElementAt(SelectedDataCenterIndex);
                SelectedDataCenterId = Sheets.PhysicalDataCenters.FirstOrDefault(x => x.Value.Name == dataCenterName).Key;
            }
            ImGuiHelpers.ScaledDummy(1f);
        }
    }

    private void DrawSocialList(SocialList socialList)
    {
        var listName = SocialListService.GetSocialListName(socialList.ListType, socialList.ListNumber);
        Helper.TextColored(ImGuiColors.DalamudViolet, listName);
        var addPlayers = socialList.AddPlayers;
        if (Helper.Checkbox(TrackPlayersLabel, listName, ref addPlayers, help: AddPlayersHelp(socialList)))
        {
            socialList.AddPlayers = addPlayers;
            socialList.Id = SocialListService.AddOrUpdateSocialList(socialList);
        }

        var syncWithCategory = socialList.SyncWithCategory;
        if (Helper.Checkbox(SyncGroupLabel, listName, ref syncWithCategory, help: SyncGroupHelp))
        {
            if (syncWithCategory)
            {
                socialList.SyncWithCategory = syncWithCategory;
                socialList.Id = SocialListService.AddOrUpdateSocialList(socialList);
            }
            else
            {
                SocialListToUnsync = new Tuple<ActionRequest, SocialList>(ActionRequest.Pending, socialList);
            }
        }

        DrawSyncConfirmation(socialList);
        DrawSyncedGroupName(socialList);

        var disableCategoryBox = CategoryNames.Count == 1;
        using (ImRaii.Disabled(disableCategoryBox))
        {
            var selectedCategoryIndex = 0;
            var categoryName = ServiceContext.CategoryService.GetCategory(socialList.DefaultCategoryId)?.Name;
            if (!string.IsNullOrEmpty(categoryName))
            {
                selectedCategoryIndex = CategoryNames.ToList().IndexOf(categoryName);
            }

            if (Helper.Combo(Language.DefaultCategory, listName, ref selectedCategoryIndex, CategoryNames, 140, Language.SocialListDefaultCategoryHelpText))
            {
                var category = ServiceContext.CategoryService.GetCategoryByName(CategoryNames.ElementAt(selectedCategoryIndex));
                if (category?.Id != null)
                {
                    socialList.DefaultCategoryId = category.Id;
                    socialList.Id = SocialListService.AddOrUpdateSocialList(socialList);
                }
                else if (selectedCategoryIndex == 0)
                {
                    socialList.DefaultCategoryId = 0;
                    socialList.Id = SocialListService.AddOrUpdateSocialList(socialList);
                }
            }
        }

        ImGuiHelpers.ScaledDummy(3f);
    }

    private void DrawSyncedGroupName(SocialList socialList)
    {
        if (!socialList.SyncWithCategory || SocialListToUnsync != null)
            return;

        var groupName = ServiceContext.CategoryService.GetSyncedCategory(socialList.Id)?.Name;
        if (!string.IsNullOrEmpty(groupName))
            ImGui.TextDisabled(string.Format(SyncedGroupFormat, groupName));
    }

    private void DrawSyncConfirmation(SocialList socialList)
    {
        if (SocialListToUnsync == null || SocialListToUnsync.Item2.Id != socialList.Id)
            return;

        ImGui.AlignTextToFramePadding();
        Helper.TextColored(ImGuiColors.DalamudYellow, UnsyncPrompt);
        ImGui.SameLine();
        if (Helper.GlassButton($"{Language.Cancel}##Unsync{socialList.Id}"))
            SocialListToUnsync = null;

        if (SocialListToUnsync == null)
            return;

        ImGui.SameLine();
        if (!Helper.GlassButton($"{DeleteGroupLabel}##Unsync{socialList.Id}"))
            return;

        socialList.SyncWithCategory = false;
        socialList.Id = SocialListService.AddOrUpdateSocialList(socialList);
        SocialListService.DeleteSyncedCategory(socialList.Id);
        SocialListToUnsync = null;
    }
}
