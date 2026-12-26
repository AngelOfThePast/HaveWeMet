using System;
using System.Collections.Generic;
using System.Linq;
using System.Numerics;
using Dalamud.Interface;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using Glasswork;
using Glasswork.Backend;

namespace HaveWeMet;

public class GroupSettingsTab : SettingsScreenBase
{
    #region Fields

    private const string GroupMenuPopupId = "##GroupContextMenu";
    private const float GroupMenuWidth = 200f;
    private const int MaxNameLength = 50;
    private const float SectionSpacing = 2f;
    private const ImGuiWindowFlags ColumnFlags = ImGuiWindowFlags.AlwaysUseWindowPadding | ImGuiWindowFlags.NoBackground;
    private const int GroupPickerWidth = 250;
    private const float ConfigTabsTopSpacing = 3f;
    private const float ConfigTabsIndent = 6f;

    #endregion

    #region Properties

    private TabSelector Tabs { get; } = new("CategoryTabs");
    private TabSelector OverrideTabs { get; } = new("CategoryOverrideTabs");
    private ConfirmPrompt GroupPrompt { get; } = new("##GroupManagePrompt");
    private RenamePrompt GroupRename { get; } = new("##RenameGroup", Language.RenameGroup, MaxNameLength);
    private NewItemInput NewGroupInput { get; } = new("AddCategoryInput", Language.NewGroupHint, Language.AddGroup, Language.ClickGroupHint, MaxNameLength);
    private ClickableRows GroupRows { get; } = new();
    private PlayerConfig? WorkingGroupConfig { get; set; }
    private int WorkingGroupId { get; set; } = -1;
    private bool HasUnsavedGroupChanges { get; set; }
    private DragToReorder SettingsGroupOrder { get; } = new();
    private int MenuGroupId { get; set; }
    private bool MenuOpenRequested { get; set; }
    private float RowLabelHeight { get; set; }

    #endregion

    #region Drawing

    public override void Draw()
    {
        var settingsGroups = ServiceContext.GroupService.GetSettingsGroups();
        var tabs = new List<TabOption> { new(Language.Manage, this.DrawGroupManagementTab) };
        if (settingsGroups.Count > 0)
        {
            tabs.Add(new TabOption(Language.Settings, () => this.DrawEditGroupsTab(settingsGroups)));
        }

        this.Tabs.Draw(tabs);
    }

    private void DrawEditGroupsTab(List<Group> groups)
    {
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
        {
            PanelText.Wrapped(Language.GroupSettingsExplanation);
        }

        ImGuiHelpers.ScaledDummy(SectionSpacing);
        var groupNames = groups.Select(g => g.Name)
                               .ToList();
        var selectedIndex = Math.Max(groups.FindIndex(g => g.Id == this.WorkingGroupId), 0);
        Dropdown.DrawRow(Language.SelectGroup, ref selectedIndex, groupNames, GroupPickerWidth);
        var selectedGroup = groups[selectedIndex];
        ImGuiHelpers.ScaledDummy(ConfigTabsTopSpacing);
        using var indent = ImRaii.PushIndent(ConfigTabsIndent);
        if (this.WorkingGroupId != selectedGroup.Id)
        {
            this.WorkingGroupId = selectedGroup.Id;
            this.WorkingGroupConfig = null;
            this.HasUnsavedGroupChanges = false;
        }

        if (this.WorkingGroupConfig == null || !this.HasUnsavedGroupChanges)
        {
            this.WorkingGroupConfig = selectedGroup.PlayerConfig.Clone();
        }

        this.WorkingGroupConfig.PlayerConfigType = PlayerConfigType.Group;
        var drawnConfig = PlayerSettingsTabs.DrawGroupConfigTabs(this.OverrideTabs, this.WorkingGroupConfig, has_footer: true);
        this.DrawSaveGroupButton(selectedGroup);
        if (drawnConfig.IsChanged)
        {
            drawnConfig.IsChanged = false;
            this.HasUnsavedGroupChanges = true;
        }
    }

    private void DrawSaveGroupButton(Group edited_group)
    {
        if (FooterButton.DrawRight(Language.Save, Language.SaveGroupSettingsTooltip, this.HasUnsavedGroupChanges) && this.WorkingGroupConfig != null)
        {
            edited_group.PlayerConfig = this.WorkingGroupConfig.Clone();
            PlayerConfigService.UpdateGroupConfig(edited_group.Id, edited_group.PlayerConfig);
            PlayerConfigService.PruneRedundantPlayerOverrides();
            ServiceContext.PlayerDataService.RefreshAllPlayers();
            this.NotifyConfigChanged();
            this.HasUnsavedGroupChanges = false;
        }
    }

    private void DrawGroupManagementTab()
    {
        var rightColumnX = ImGui.GetCursorScreenPos().X + ((ImGui.GetContentRegionAvail().X + ImGui.GetStyle().ItemSpacing.X) / 2f) + ImGui.GetStyle().WindowPadding.X;
        var newGroupName = this.NewGroupInput.Draw(rightColumnX);
        if (newGroupName != null)
        {
            ServiceContext.GroupService.CreateGroup(newGroupName);
            this.NotifyConfigChanged();
        }

        ImGuiHelpers.ScaledDummy(SectionSpacing);
        var columnSize = new Vector2((ImGui.GetContentRegionAvail().X - ImGui.GetStyle().ItemSpacing.X) / 2f, 0f);
        var wrapWidth = columnSize.X - (ImGui.GetStyle().WindowPadding.X * 2f);
        var captionHeight = Math.Max(ImGui.CalcTextSize(Language.PlainGroupsCaption, false, wrapWidth).Y, ImGui.CalcTextSize(Language.GroupsWithSettingsCaption, false, wrapWidth).Y);
        using (var column = ImRaii.Child("PlainGroupsColumn", columnSize, false, ColumnFlags))
        {
            if (column.Success)
            {
                this.DrawPlainGroups(captionHeight);
            }
        }

        ImGui.SameLine();
        using (var column = ImRaii.Child("SettingsGroupsColumn", columnSize, false, ColumnFlags))
        {
            if (column.Success)
            {
                this.DrawSettingsGroups(captionHeight);
            }
        }

        this.DrawGroupMenu();
        this.GroupPrompt.Draw();
        this.GroupRename.Draw();
    }

    private static void DrawListHeading(string heading, string caption, float caption_height)
    {
        SettingsSection.Heading(heading);
        var captionTop = ImGui.GetCursorPosY();
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
        {
            PanelText.Wrapped(caption);
        }

        ImGui.SetCursorPosY(captionTop + caption_height + ImGui.GetStyle().ItemSpacing.Y);
    }

    private void DrawPlainGroups(float caption_height)
    {
        DrawListHeading(Language.Groups, Language.PlainGroupsCaption, caption_height);
        var groups = ServiceContext.GroupService.GetPlainGroups();
        Gw.BeginCard(0f, null);
        if (groups.Count == 0)
        {
            ImGui.TextDisabled(Language.None);
        }

        foreach (var group in groups)
        {
            using var idScope = ImRaii.PushId(group.Id);
            var rowMin = ImGui.GetCursorScreenPos();
            var rowWidth = ImGui.GetContentRegionAvail().X;
            Gw.BeginRow(group.Name, default, $"PlainGroup{group.Id}");
            using (ImRaii.Group())
            {
                if (GlassControls.IconButton(FontAwesomeIcon.ArrowRight, ButtonStyle.Default, ButtonSize.Small, Language.GiveGroupSettings))
                {
                    this.MoveToSettings(group);
                }
            }

            var isArrowHovered = ImGui.IsItemHovered();
            Gw.EndRow();
            this.OpenMenuOnClick(group, rowMin, rowWidth, isArrowHovered);
        }

        Gw.EndCard();
    }

    private void DrawSettingsGroups(float caption_height)
    {
        DrawListHeading(Language.GroupsWithSettings, Language.GroupsWithSettingsCaption, caption_height);
        var groups = ServiceContext.GroupService.GetSettingsGroups();
        this.SettingsGroupOrder.BeginList();
        Gw.BeginCard(0f, null);
        if (groups.Count == 0)
        {
            ImGui.TextDisabled(Language.None);
        }

        for (var index = 0; index < groups.Count; index++)
        {
            this.SettingsGroupOrder.AddRow();
            this.DrawSettingsGroup(groups[index], index);
        }

        var listEnd = ImGui.GetCursorScreenPos();
        var listWidth = ImGui.GetContentRegionAvail().X;
        Gw.EndCard();
        var move = this.SettingsGroupOrder.EndList(listEnd, listWidth);
        if (move != null)
        {
            var orderedIds = groups.Select(g => g.Id)
                                   .ToList();
            orderedIds.RemoveAt(move.Value.From);
            orderedIds.Insert(move.Value.To, groups[move.Value.From].Id);
            ServiceContext.GroupService.ReorderSettingsGroups(orderedIds);
            this.NotifyConfigChanged();
        }
    }

    private void DrawSettingsGroup(Group group, int index)
    {
        using var idScope = ImRaii.PushId(group.Id);
        var rowMin = ImGui.GetCursorScreenPos();
        var rowWidth = ImGui.GetContentRegionAvail().X;
        Gw.BeginRow(string.Empty, default, $"SettingsGroup{group.Id}");
        using (ImRaii.Group())
        {
            GlassControls.IconButton(FontAwesomeIcon.GripLines, ButtonStyle.Plain, ButtonSize.Small, Language.DragToChangePriority);
        }

        var gripTop = ImGui.GetItemRectMin().Y;
        var gripHeight = ImGui.GetItemRectSize().Y;
        var isGripHovered = ImGui.IsItemHovered();
        this.SettingsGroupOrder.UseLastItemAsGrip(index);
        Gw.EndRow();

        var nextRow = ImGui.GetCursorScreenPos();
        ImGui.SetCursorScreenPos(new Vector2(rowMin.X, gripTop));
        using (ImRaii.Group())
        {
            if (GlassControls.IconButton(FontAwesomeIcon.ArrowLeft, ButtonStyle.Default, ButtonSize.Small, Language.RemoveGroupSettings))
            {
                this.AskToRemoveSettings(group);
            }
        }

        var isArrowHovered = ImGui.IsItemHovered();
        var labelLeft = ImGui.GetItemRectMax().X + ImGui.GetStyle().ItemSpacing.X;
        var labelHeight = this.RowLabelHeight > 0f ? this.RowLabelHeight : ImGui.GetTextLineHeight();
        ImGui.SetCursorScreenPos(new Vector2(labelLeft, gripTop + ((gripHeight - labelHeight) / 2f)));
        Gw.Text($"{index + 1}. {group.Name}", TextRole.Body, null);
        this.RowLabelHeight = ImGui.GetItemRectSize().Y;
        ImGui.SetCursorScreenPos(nextRow);
        this.OpenMenuOnClick(group, rowMin, rowWidth, isGripHovered || isArrowHovered);
    }

    private void OpenMenuOnClick(Group group, Vector2 row_min, float row_width, bool is_button_hovered)
    {
        if (this.GroupRows.Draw(group.Id, row_min, row_width, is_button_hovered || this.SettingsGroupOrder.IsDragging))
        {
            this.MenuGroupId = group.Id;
            this.MenuOpenRequested = true;
        }
    }

    private void DrawGroupMenu()
    {
        if (this.MenuOpenRequested)
        {
            ImGui.OpenPopup(GroupMenuPopupId);
            this.MenuOpenRequested = false;
        }

        ImGui.SetNextWindowSize(new Vector2(GroupMenuWidth * ImGuiHelpers.GlobalScale, 0f));
        using var popup = CardPopup.Begin(GroupMenuPopupId);
        if (!popup.Success)
        {
            return;
        }

        var group = ServiceContext.GroupService.GetGroup(this.MenuGroupId);
        if (group == null)
        {
            ImGui.CloseCurrentPopup();
            return;
        }

        if (GlassMenu.Item(Language.Rename, FontAwesomeIcon.Pen))
        {
            this.GroupRename.Open(group.Name, n => this.RenameGroup(group.Id, n));
        }

        if (group.HasSettings)
        {
            if (GlassMenu.Item(Language.RemoveSettings, FontAwesomeIcon.ArrowLeft))
            {
                this.AskToRemoveSettings(group);
            }
        }
        else if (GlassMenu.Item(Language.AddSettings, FontAwesomeIcon.ArrowRight))
        {
            this.MoveToSettings(group);
        }

        if (group.IsDynamicGroup())
        {
            if (GlassMenu.Item(Language.ResetName, FontAwesomeIcon.Redo))
            {
                SocialListService.ResetGroupName(group);
                this.NotifyConfigChanged();
            }
        }
        else if (GlassMenu.Item(Language.Delete, FontAwesomeIcon.Trash))
        {
            this.GroupPrompt.AskToDelete(string.Format(Language.DeleteGroupQuestion, group.Name), () => this.DeleteGroup(group));
        }
    }

    #endregion

    #region Actions

    private void MoveToSettings(Group group)
    {
        ServiceContext.GroupService.MoveGroupToSettings(group.Id);
        this.NotifyConfigChanged();
    }

    private void AskToRemoveSettings(Group group)
    {
        var question = string.Format(Language.RemoveGroupSettingsQuestion, group.Name);
        this.GroupPrompt.Ask(question, new PromptChoice(Language.DeleteSettings, () => this.RemoveSettings(group.Id)), new PromptChoice(Language.Cancel, () => { }));
    }

    private void RemoveSettings(int group_id)
    {
        ServiceContext.GroupService.RemoveGroupSettings(group_id);
        this.ForgetUnsavedChanges(group_id);
        this.NotifyConfigChanged();
    }

    private void DeleteGroup(Group group_to_delete)
    {
        ServiceContext.GroupService.DeleteGroup(group_to_delete);
        this.ForgetUnsavedChanges(group_to_delete.Id);
        this.NotifyConfigChanged();
    }

    private void RenameGroup(int group_id, string new_name)
    {
        var group = ServiceContext.GroupService.GetGroup(group_id);
        if (group != null)
        {
            group.Name = new_name;
            ServiceContext.GroupService.UpdateGroup(group);
            this.NotifyConfigChanged();
        }
    }

    private void ForgetUnsavedChanges(int group_id)
    {
        if (this.WorkingGroupId == group_id)
        {
            this.WorkingGroupId = -1;
        }
    }

    #endregion
}
