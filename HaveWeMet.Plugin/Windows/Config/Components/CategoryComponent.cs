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
using HaveWeMet.Domain;
using HaveWeMet.Models;
using HaveWeMet.Resource;
using HaveWeMet.Windows.Components;

namespace HaveWeMet.Windows.Config.Components;

public class CategoryComponent : ConfigViewComponent
{
    #region Fields

    private const string ManageTabLabel = "Manage";
    private const string SaveLabel = "Save";
    private const string SaveTooltip = "Saving group settings updates every player in this group who uses them. Players with a custom setting that now matches the group go back to using it.";
    private const string SettingsExplanation = "Players in a group use the group's settings instead of the defaults. A player in more than one group uses the settings of the highest priority group, the one nearest the top of Groups with settings on the Manage tab. A setting you change on the player themselves still wins.";
    private const string PlainGroupsHeading = "Groups";
    private const string PlainGroupsCaption = "Click the -> to give a group settings, and click the <- to remove a group's settings.";
    private const string SettingsGroupsHeading = "Groups with settings";
    private const string SettingsGroupsCaption = "The top of the list is the highest priority. You can click and drag the = to change the priority of the groups.";
    private const string EmptyListText = "None";
    private const string RenameLabel = "Rename";
    private const string AddSettingsLabel = "Add Settings";
    private const string RemoveSettingsLabel = "Remove Settings";
    private const string ResetNameLabel = "Reset Name";
    private const string GroupMenuPopupId = "##GroupContextMenu";
    private const float GroupMenuWidth = 200f;
    private const string MoveInTooltip = "Give this group settings";
    private const string MoveOutTooltip = "Remove this group's settings";
    private const string DragTooltip = "Drag to change priority";
    private const string DeleteLabel = "Delete";
    private const string RemoveSettingsQuestion = "Delete the settings for {0}? The group and its players stay.";
    private const string DeleteSettingsLabel = "Delete Settings";
    private const string CancelLabel = "Cancel";
    private const string RenamePopupId = "##RenameGroup";
    private const string RenameHeading = "Rename group";
    private const int MaxNameLength = 50;
    private const float DropLineThickness = 2f;
    private const string AddGroupTooltip = "Add group";
    private const string GroupClickHint = "Click on a group to rename or delete it.";
    private const float SectionSpacing = 2f;
    private const int GroupPickerWidth = 250;
    private const float ConfigTabsTopSpacing = 3f;
    private const float ConfigTabsIndent = 6f;
    private readonly PillTabs Tabs = new("CategoryTabs");
    private readonly PillTabs OverrideTabs = new("CategoryOverrideTabs");
    private readonly ConfirmPrompt GroupPrompt = new("##GroupManagePrompt");
    private readonly RenamePrompt GroupRename = new(RenamePopupId, RenameHeading, MaxNameLength);
    private readonly NewItemInput NewGroupInput = new("AddCategoryInput", Language.NewCategoryHint, AddGroupTooltip, GroupClickHint, MaxNameLength);
    private readonly ClickableRows GroupRows = new();
    private PlayerConfig? WorkingGroupConfig;
    private int WorkingGroupId = -1;
    private bool HasUnsavedGroupChanges;
    private int SelectedCategoryIndex;
    private int DraggingGroupId;
    private readonly List<float> SettingsRowTops = [];
    private float SettingsListBottom;
    private int MenuGroupId;
    private bool MenuOpenRequested;
    private float RowLabelHeight;

    #endregion

    #region Methods

    public override void Draw()
    {
        var settingsGroups = ServiceContext.CategoryService.GetSettingsCategories();
        var tabs = new List<PillTab> { new(ManageTabLabel, DrawCategoryManagementTab) };
        if (settingsGroups.Count > 0)
        {
            tabs.Add(new PillTab(Language.Settings, () => DrawEditCategoriesTab(settingsGroups)));
        }

        Tabs.Draw(tabs);
    }

    private void DrawEditCategoriesTab(IReadOnlyList<Category> categories)
    {
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
        {
            Helper.TextWrapped(SettingsExplanation);
        }

        ImGuiHelpers.ScaledDummy(SectionSpacing);
        var categoryNames = categories.Select(category => category.Name).ToList();
        Helper.Combo(Language.SelectCategory, ref SelectedCategoryIndex, categoryNames, GroupPickerWidth);
        if (SelectedCategoryIndex >= 0 && SelectedCategoryIndex < categories.Count)
        {
            DrawTabBar(categories[SelectedCategoryIndex]);
        }
    }

    private void DrawTabBar(Category category)
    {
        ImGuiHelpers.ScaledDummy(ConfigTabsTopSpacing);
        ImGuiHelpers.ScaledIndent(ConfigTabsIndent);
        if (WorkingGroupId != category.Id)
        {
            WorkingGroupId = category.Id;
            WorkingGroupConfig = null;
            HasUnsavedGroupChanges = false;
        }

        if (WorkingGroupConfig == null || !HasUnsavedGroupChanges)
        {
            WorkingGroupConfig = category.PlayerConfig.Clone();
        }

        WorkingGroupConfig.PlayerConfigType = PlayerConfigType.Category;
        var drawnConfig = PlayerConfigComponent.DrawCategoryConfigTabs(OverrideTabs, WorkingGroupConfig, () => DrawSaveGroupButton(category));
        if (!drawnConfig.IsChanged)
        {
            return;
        }

        drawnConfig.IsChanged = false;
        HasUnsavedGroupChanges = true;
    }

    private void DrawSaveGroupButton(Category category)
    {
        if (Helper.FooterButton(SaveLabel, SaveTooltip, HasUnsavedGroupChanges))
        {
            SaveGroupSettings(category);
        }
    }

    private void SaveGroupSettings(Category category)
    {
        if (WorkingGroupConfig == null)
        {
            return;
        }

        category.PlayerConfig = WorkingGroupConfig.Clone();
        PlayerConfigService.UpdateCategoryConfig(category.Id, category.PlayerConfig);
        PlayerConfigService.PruneRedundantPlayerOverrides();
        ServiceContext.PlayerDataService.RefreshAllPlayers();
        NotifyConfigChanged();
        HasUnsavedGroupChanges = false;
    }

    private void DrawCategoryManagementTab()
    {
        DrawNewCategoryInput();
        ImGuiHelpers.ScaledDummy(SectionSpacing);

        var columnWidth = (ImGui.GetContentRegionAvail().X - ImGui.GetStyle().ItemSpacing.X) / 2f;
        var captionHeight = CaptionHeight(columnWidth);
        DrawColumn("PlainGroupsColumn", columnWidth, () => DrawPlainGroups(captionHeight));
        ImGui.SameLine();
        DrawColumn("SettingsGroupsColumn", columnWidth, () => DrawSettingsGroups(captionHeight));

        DrawGroupMenu();
        GroupPrompt.Draw();
        GroupRename.Draw();
    }

    private static void DrawColumn(string id, float width, Action drawContent)
    {
        using var child = ImRaii.Child(id, new Vector2(width, 0f), false, ImGuiWindowFlags.AlwaysUseWindowPadding | ImGuiWindowFlags.NoBackground);
        if (child.Success)
        {
            drawContent();
        }
    }

    private static float CaptionHeight(float columnWidth)
    {
        var wrapWidth = columnWidth - (ImGui.GetStyle().WindowPadding.X * 2f);
        var plain = ImGui.CalcTextSize(PlainGroupsCaption, false, wrapWidth).Y;
        var settings = ImGui.CalcTextSize(SettingsGroupsCaption, false, wrapWidth).Y;
        return Math.Max(plain, settings);
    }

    private static void DrawListHeading(string heading, string caption, float captionHeight)
    {
        SettingsSection.Heading(heading);
        var captionTop = ImGui.GetCursorPosY();
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
        {
            Helper.TextWrapped(caption);
        }

        ImGui.SetCursorPosY(captionTop + captionHeight + ImGui.GetStyle().ItemSpacing.Y);
    }

    private void DrawPlainGroups(float captionHeight)
    {
        DrawListHeading(PlainGroupsHeading, PlainGroupsCaption, captionHeight);
        var groups = ServiceContext.CategoryService.GetPlainCategories();
        Gw.BeginCard(0f, null);
        if (groups.Count == 0)
        {
            ImGui.TextDisabled(EmptyListText);
        }

        foreach (var group in groups)
        {
            using var id = ImRaii.PushId(group.Id);
            var rowMin = ImGui.GetCursorScreenPos();
            var rowWidth = ImGui.GetContentRegionAvail().X;
            Gw.BeginRow(group.Name, default, $"PlainGroup{group.Id}");
            ImGui.BeginGroup();
            if (GlassControls.IconButton(FontAwesomeIcon.ArrowRight, ButtonStyle.Default, ButtonSize.Small, MoveInTooltip))
            {
                MoveToSettings(group);
            }

            ImGui.EndGroup();
            var buttonsHovered = ImGui.IsItemHovered();
            Gw.EndRow();
            HandleRowInteraction(group, rowMin, rowWidth, buttonsHovered);
        }

        Gw.EndCard();
    }

    private void DrawSettingsGroups(float captionHeight)
    {
        DrawListHeading(SettingsGroupsHeading, SettingsGroupsCaption, captionHeight);
        var groups = ServiceContext.CategoryService.GetSettingsCategories();
        SettingsRowTops.Clear();
        Gw.BeginCard(0f, null);
        if (groups.Count == 0)
        {
            ImGui.TextDisabled(EmptyListText);
        }

        for (var position = 0; position < groups.Count; position++)
        {
            var group = groups[position];
            using var id = ImRaii.PushId(group.Id);
            var rowMin = ImGui.GetCursorScreenPos();
            var rowWidth = ImGui.GetContentRegionAvail().X;
            SettingsRowTops.Add(rowMin.Y);
            Gw.BeginRow(string.Empty, default, $"SettingsGroup{group.Id}");
            ImGui.BeginGroup();
            GlassControls.IconButton(FontAwesomeIcon.GripLines, ButtonStyle.Plain, ButtonSize.Small, DragTooltip);
            ImGui.EndGroup();
            var gripTop = ImGui.GetItemRectMin().Y;
            var gripHeight = ImGui.GetItemRectSize().Y;
            var buttonsHovered = ImGui.IsItemHovered();
            if (ImGui.IsItemActive() && ImGui.IsMouseDragging(ImGuiMouseButton.Left))
            {
                DraggingGroupId = group.Id;
            }

            Gw.EndRow();
            buttonsHovered |= DrawSettingsRowLeading(group, $"{position + 1}. {group.Name}", rowMin.X, gripTop, gripHeight);
            HandleRowInteraction(group, rowMin, rowWidth, buttonsHovered);
        }

        SettingsListBottom = ImGui.GetCursorScreenPos().Y;
        var cardLeft = ImGui.GetCursorScreenPos().X;
        var cardWidth = ImGui.GetContentRegionAvail().X;
        Gw.EndCard();

        HandleDrag(groups, cardLeft, cardWidth);
    }

    private bool DrawSettingsRowLeading(Category group, string label, float rowLeft, float gripTop, float gripHeight)
    {
        var resume = ImGui.GetCursorScreenPos();
        ImGui.SetCursorScreenPos(new Vector2(rowLeft, gripTop));
        ImGui.BeginGroup();
        if (GlassControls.IconButton(FontAwesomeIcon.ArrowLeft, ButtonStyle.Default, ButtonSize.Small, MoveOutTooltip))
        {
            AskToRemoveSettings(group);
        }

        ImGui.EndGroup();
        var hovered = ImGui.IsItemHovered();
        var labelLeft = ImGui.GetItemRectMax().X + ImGui.GetStyle().ItemSpacing.X;
        var labelHeight = RowLabelHeight > 0f ? RowLabelHeight : ImGui.GetTextLineHeight();
        ImGui.SetCursorScreenPos(new Vector2(labelLeft, gripTop + ((gripHeight - labelHeight) / 2f)));
        Gw.Text(label, TextRole.Body, null);
        RowLabelHeight = ImGui.GetItemRectSize().Y;
        ImGui.SetCursorScreenPos(resume);
        return hovered;
    }

    private void HandleRowInteraction(Category group, Vector2 rowMin, float rowWidth, bool buttonsHovered)
    {
        if (!GroupRows.Draw(group.Id, rowMin, rowWidth, buttonsHovered || DraggingGroupId != 0))
        {
            return;
        }

        MenuGroupId = group.Id;
        MenuOpenRequested = true;
    }

    private void DrawGroupMenu()
    {
        if (MenuOpenRequested)
        {
            ImGui.OpenPopup(GroupMenuPopupId);
            MenuOpenRequested = false;
        }

        ImGui.SetNextWindowSize(new Vector2(GroupMenuWidth * ImGuiHelpers.GlobalScale, 0f));
        using var popup = Helper.BeginCardPopup(GroupMenuPopupId);
        if (!popup.Success)
        {
            return;
        }

        var group = ServiceContext.CategoryService.GetCategoryById(MenuGroupId);
        if (group == null)
        {
            ImGui.CloseCurrentPopup();
            return;
        }

        DrawGroupMenuItems(group);
    }

    private void DrawGroupMenuItems(Category group)
    {
        if (Helper.CardMenuItem(RenameLabel, FontAwesomeIcon.Pen))
        {
            GroupRename.Open(group.Name, name => RenameGroup(group.Id, name));
        }

        if (group.HasSettings)
        {
            if (Helper.CardMenuItem(RemoveSettingsLabel, FontAwesomeIcon.ArrowLeft))
            {
                AskToRemoveSettings(group);
            }
        }
        else if (Helper.CardMenuItem(AddSettingsLabel, FontAwesomeIcon.ArrowRight))
        {
            MoveToSettings(group);
        }

        if (group.IsDynamicCategory())
        {
            if (Helper.CardMenuItem(ResetNameLabel, FontAwesomeIcon.Redo))
            {
                SocialListService.ResetCategoryName(group);
                NotifyConfigChanged();
            }
        }
        else if (Helper.CardMenuItem(DeleteLabel, FontAwesomeIcon.Trash))
        {
            DeleteGroup(group);
        }
    }

    private void MoveToSettings(Category group)
    {
        ServiceContext.CategoryService.MoveCategoryToSettings(group.Id);
        NotifyConfigChanged();
    }

    private void HandleDrag(IReadOnlyList<Category> groups, float cardLeft, float cardWidth)
    {
        if (DraggingGroupId == 0)
        {
            return;
        }

        var fromIndex = groups.ToList().FindIndex(group => group.Id == DraggingGroupId);
        if (fromIndex < 0 || SettingsRowTops.Count != groups.Count)
        {
            DraggingGroupId = 0;
            return;
        }

        var slot = DropSlot(ImGui.GetMousePos().Y);
        if (ImGui.IsMouseDown(ImGuiMouseButton.Left))
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeNs);
            DrawDropLine(slot, cardLeft, cardWidth);
            return;
        }

        DraggingGroupId = 0;
        var toIndex = slot > fromIndex ? slot - 1 : slot;
        if (toIndex == fromIndex)
        {
            return;
        }

        var orderedIds = groups.Select(group => group.Id).ToList();
        var movedId = orderedIds[fromIndex];
        orderedIds.RemoveAt(fromIndex);
        orderedIds.Insert(toIndex, movedId);
        ServiceContext.CategoryService.ReorderSettingsCategories(orderedIds);
        NotifyConfigChanged();
    }

    private int DropSlot(float mouseY)
    {
        var slot = 0;
        for (var i = 0; i < SettingsRowTops.Count; i++)
        {
            var rowBottom = i + 1 < SettingsRowTops.Count ? SettingsRowTops[i + 1] : SettingsListBottom;
            if (mouseY > (SettingsRowTops[i] + rowBottom) / 2f)
            {
                slot = i + 1;
            }
        }

        return slot;
    }

    private void DrawDropLine(int slot, float cardLeft, float cardWidth)
    {
        var y = slot < SettingsRowTops.Count ? SettingsRowTops[slot] : SettingsListBottom;
        var color = Plugin.Glass.Look.Accent.ToAbgr();
        ImGui.GetForegroundDrawList().AddLine(new Vector2(cardLeft, y), new Vector2(cardLeft + cardWidth, y), color, DropLineThickness * ImGuiHelpers.GlobalScale);
    }

    private void DeleteGroup(Category group)
    {
        ServiceContext.CategoryService.DeleteCategory(group);
        if (WorkingGroupId == group.Id)
        {
            WorkingGroupId = -1;
        }

        NotifyConfigChanged();
    }

    private void AskToRemoveSettings(Category group)
    {
        var groupId = group.Id;
        GroupPrompt.Ask(
            string.Format(RemoveSettingsQuestion, group.Name),
            new PromptChoice(DeleteSettingsLabel, () =>
            {
                ServiceContext.CategoryService.RemoveCategorySettings(groupId);
                if (WorkingGroupId == groupId)
                {
                    WorkingGroupId = -1;
                }

                NotifyConfigChanged();
            }),
            new PromptChoice(CancelLabel, () => { }));
    }

    private void RenameGroup(int groupId, string name)
    {
        var group = ServiceContext.CategoryService.GetCategoryById(groupId);
        if (group == null)
        {
            return;
        }

        group.Name = name;
        ServiceContext.CategoryService.UpdateCategory(group);
        NotifyConfigChanged();
    }

    private void DrawNewCategoryInput()
    {
        var rightColumnX = ImGui.GetCursorScreenPos().X + ((ImGui.GetContentRegionAvail().X + ImGui.GetStyle().ItemSpacing.X) / 2f) + ImGui.GetStyle().WindowPadding.X;
        var name = NewGroupInput.Draw(rightColumnX);
        if (name == null)
        {
            return;
        }

        ServiceContext.CategoryService.CreateCategory(name);
        NotifyConfigChanged();
    }

    #endregion
}
