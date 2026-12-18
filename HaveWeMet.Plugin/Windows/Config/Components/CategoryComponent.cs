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
        var tabs = new List<PillTab> { new(ManageTabLabel, this.DrawCategoryManagementTab) };
        if (settingsGroups.Count > 0)
        {
            tabs.Add(new PillTab(Language.Settings, () => this.DrawEditCategoriesTab(settingsGroups)));
        }

        this.Tabs.Draw(tabs);
    }

    private void DrawEditCategoriesTab(IReadOnlyList<Category> categories)
    {
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
        {
            Helper.TextWrapped(SettingsExplanation);
        }

        ImGuiHelpers.ScaledDummy(SectionSpacing);
        var categoryNames = categories.Select(c => c.Name)
                                      .ToList();
        Helper.Combo(Language.SelectCategory, ref this.SelectedCategoryIndex, categoryNames, GroupPickerWidth);
        if (this.SelectedCategoryIndex >= 0 &&
            this.SelectedCategoryIndex < categories.Count)
        {
            this.DrawTabBar(categories[this.SelectedCategoryIndex]);
        }
    }

    private void DrawTabBar(Category category)
    {
        ImGuiHelpers.ScaledDummy(ConfigTabsTopSpacing);
        ImGuiHelpers.ScaledIndent(ConfigTabsIndent);
        if (this.WorkingGroupId != category.Id)
        {
            this.WorkingGroupId = category.Id;
            this.WorkingGroupConfig = null;
            this.HasUnsavedGroupChanges = false;
        }

        if (this.WorkingGroupConfig == null ||
            !this.HasUnsavedGroupChanges)
        {
            this.WorkingGroupConfig = category.PlayerConfig.Clone();
        }

        this.WorkingGroupConfig.PlayerConfigType = PlayerConfigType.Category;
        var drawnConfig = PlayerConfigComponent.DrawCategoryConfigTabs(this.OverrideTabs, this.WorkingGroupConfig, () => this.DrawSaveGroupButton(category));
        if (!drawnConfig.IsChanged)
        {
            return;
        }

        drawnConfig.IsChanged = false;
        this.HasUnsavedGroupChanges = true;
    }

    private void DrawSaveGroupButton(Category category)
    {
        if (Helper.FooterButton(SaveLabel, SaveTooltip, this.HasUnsavedGroupChanges))
        {
            this.SaveGroupSettings(category);
        }
    }

    private void SaveGroupSettings(Category category)
    {
        if (this.WorkingGroupConfig == null)
        {
            return;
        }

        category.PlayerConfig = this.WorkingGroupConfig.Clone();
        PlayerConfigService.UpdateCategoryConfig(category.Id, category.PlayerConfig);
        PlayerConfigService.PruneRedundantPlayerOverrides();
        ServiceContext.PlayerDataService.RefreshAllPlayers();
        this.NotifyConfigChanged();
        this.HasUnsavedGroupChanges = false;
    }

    private void DrawCategoryManagementTab()
    {
        this.DrawNewCategoryInput();
        ImGuiHelpers.ScaledDummy(SectionSpacing);

        var columnWidth = (ImGui.GetContentRegionAvail().X - ImGui.GetStyle().ItemSpacing.X) / 2f;
        var captionHeight = CaptionHeight(columnWidth);
        DrawColumn("PlainGroupsColumn", columnWidth, () => this.DrawPlainGroups(captionHeight));
        ImGui.SameLine();
        DrawColumn("SettingsGroupsColumn", columnWidth, () => this.DrawSettingsGroups(captionHeight));

        this.DrawGroupMenu();
        this.GroupPrompt.Draw();
        this.GroupRename.Draw();
    }

    private static void DrawColumn(string id, float width, Action draw_content)
    {
        using var child = ImRaii.Child(id, new Vector2(width, 0f), false, ImGuiWindowFlags.AlwaysUseWindowPadding | ImGuiWindowFlags.NoBackground);
        if (child.Success)
        {
            draw_content();
        }
    }

    private static float CaptionHeight(float column_width)
    {
        var wrapWidth = column_width - (ImGui.GetStyle().WindowPadding.X * 2f);
        var plain = ImGui.CalcTextSize(PlainGroupsCaption, false, wrapWidth).Y;
        var settings = ImGui.CalcTextSize(SettingsGroupsCaption, false, wrapWidth).Y;
        return Math.Max(plain, settings);
    }

    private static void DrawListHeading(string heading, string caption, float caption_height)
    {
        SettingsSection.Heading(heading);
        var captionTop = ImGui.GetCursorPosY();
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
        {
            Helper.TextWrapped(caption);
        }

        ImGui.SetCursorPosY(captionTop + caption_height + ImGui.GetStyle().ItemSpacing.Y);
    }

    private void DrawPlainGroups(float caption_height)
    {
        DrawListHeading(PlainGroupsHeading, PlainGroupsCaption, caption_height);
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
                this.MoveToSettings(group);
            }

            ImGui.EndGroup();
            var buttonsHovered = ImGui.IsItemHovered();
            Gw.EndRow();
            this.HandleRowInteraction(group, rowMin, rowWidth, buttonsHovered);
        }

        Gw.EndCard();
    }

    private void DrawSettingsGroups(float caption_height)
    {
        DrawListHeading(SettingsGroupsHeading, SettingsGroupsCaption, caption_height);
        var groups = ServiceContext.CategoryService.GetSettingsCategories();
        this.SettingsRowTops.Clear();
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
            this.SettingsRowTops.Add(rowMin.Y);
            Gw.BeginRow(string.Empty, default, $"SettingsGroup{group.Id}");
            ImGui.BeginGroup();
            GlassControls.IconButton(FontAwesomeIcon.GripLines, ButtonStyle.Plain, ButtonSize.Small, DragTooltip);
            ImGui.EndGroup();
            var gripTop = ImGui.GetItemRectMin().Y;
            var gripHeight = ImGui.GetItemRectSize().Y;
            var buttonsHovered = ImGui.IsItemHovered();
            if (ImGui.IsItemActive() &&
                ImGui.IsMouseDragging(ImGuiMouseButton.Left))
            {
                this.DraggingGroupId = group.Id;
            }

            Gw.EndRow();
            buttonsHovered |= this.DrawSettingsRowLeading(group, $"{position + 1}. {group.Name}", rowMin.X, gripTop, gripHeight);
            this.HandleRowInteraction(group, rowMin, rowWidth, buttonsHovered);
        }

        this.SettingsListBottom = ImGui.GetCursorScreenPos().Y;
        var cardLeft = ImGui.GetCursorScreenPos().X;
        var cardWidth = ImGui.GetContentRegionAvail().X;
        Gw.EndCard();

        this.HandleDrag(groups, cardLeft, cardWidth);
    }

    private bool DrawSettingsRowLeading(Category group, string label, float row_left, float grip_top, float grip_height)
    {
        var resume = ImGui.GetCursorScreenPos();
        ImGui.SetCursorScreenPos(new Vector2(row_left, grip_top));
        ImGui.BeginGroup();
        if (GlassControls.IconButton(FontAwesomeIcon.ArrowLeft, ButtonStyle.Default, ButtonSize.Small, MoveOutTooltip))
        {
            this.AskToRemoveSettings(group);
        }

        ImGui.EndGroup();
        var hovered = ImGui.IsItemHovered();
        var labelLeft = ImGui.GetItemRectMax().X + ImGui.GetStyle().ItemSpacing.X;
        var labelHeight = this.RowLabelHeight > 0f ? this.RowLabelHeight : ImGui.GetTextLineHeight();
        ImGui.SetCursorScreenPos(new Vector2(labelLeft, grip_top + ((grip_height - labelHeight) / 2f)));
        Gw.Text(label, TextRole.Body, null);
        this.RowLabelHeight = ImGui.GetItemRectSize().Y;
        ImGui.SetCursorScreenPos(resume);
        return hovered;
    }

    private void HandleRowInteraction(Category group, Vector2 row_min, float row_width, bool buttons_hovered)
    {
        if (!this.GroupRows.Draw(group.Id, row_min, row_width, buttons_hovered ||
                                                               this.DraggingGroupId != 0))
        {
            return;
        }

        this.MenuGroupId = group.Id;
        this.MenuOpenRequested = true;
    }

    private void DrawGroupMenu()
    {
        if (this.MenuOpenRequested)
        {
            ImGui.OpenPopup(GroupMenuPopupId);
            this.MenuOpenRequested = false;
        }

        ImGui.SetNextWindowSize(new Vector2(GroupMenuWidth * ImGuiHelpers.GlobalScale, 0f));
        using var popup = Helper.BeginCardPopup(GroupMenuPopupId);
        if (!popup.Success)
        {
            return;
        }

        var group = ServiceContext.CategoryService.GetCategoryById(this.MenuGroupId);
        if (group == null)
        {
            ImGui.CloseCurrentPopup();
            return;
        }

        this.DrawGroupMenuItems(group);
    }

    private void DrawGroupMenuItems(Category group)
    {
        if (Helper.CardMenuItem(RenameLabel, FontAwesomeIcon.Pen))
        {
            this.GroupRename.Open(group.Name, name => this.RenameGroup(group.Id, name));
        }

        if (group.HasSettings)
        {
            if (Helper.CardMenuItem(RemoveSettingsLabel, FontAwesomeIcon.ArrowLeft))
            {
                this.AskToRemoveSettings(group);
            }
        }
        else if (Helper.CardMenuItem(AddSettingsLabel, FontAwesomeIcon.ArrowRight))
        {
            this.MoveToSettings(group);
        }

        if (group.IsDynamicCategory())
        {
            if (Helper.CardMenuItem(ResetNameLabel, FontAwesomeIcon.Redo))
            {
                SocialListService.ResetCategoryName(group);
                this.NotifyConfigChanged();
            }
        }
        else if (Helper.CardMenuItem(DeleteLabel, FontAwesomeIcon.Trash))
        {
            this.DeleteGroup(group);
        }
    }

    private void MoveToSettings(Category group)
    {
        ServiceContext.CategoryService.MoveCategoryToSettings(group.Id);
        this.NotifyConfigChanged();
    }

    private void HandleDrag(IReadOnlyList<Category> groups, float card_left, float card_width)
    {
        if (this.DraggingGroupId == 0)
        {
            return;
        }

        var fromIndex = groups.ToList()
                              .FindIndex(group => group.Id == this.DraggingGroupId);
        if (fromIndex < 0 ||
            this.SettingsRowTops.Count != groups.Count)
        {
            this.DraggingGroupId = 0;
            return;
        }

        var slot = this.DropSlot(ImGui.GetMousePos().Y);
        if (ImGui.IsMouseDown(ImGuiMouseButton.Left))
        {
            ImGui.SetMouseCursor(ImGuiMouseCursor.ResizeNs);
            this.DrawDropLine(slot, card_left, card_width);
            return;
        }

        this.DraggingGroupId = 0;
        var toIndex = slot > fromIndex ? slot - 1 : slot;
        if (toIndex == fromIndex)
        {
            return;
        }

        var orderedIds = groups.Select(g => g.Id)
                               .ToList();
        var movedId = orderedIds[fromIndex];
        orderedIds.RemoveAt(fromIndex);
        orderedIds.Insert(toIndex, movedId);
        ServiceContext.CategoryService.ReorderSettingsCategories(orderedIds);
        this.NotifyConfigChanged();
    }

    private int DropSlot(float mouse_y)
    {
        var slot = 0;
        for (var i = 0; i < this.SettingsRowTops.Count; i++)
        {
            var rowBottom = i + 1 < this.SettingsRowTops.Count ? this.SettingsRowTops[i + 1] : this.SettingsListBottom;
            if (mouse_y > (this.SettingsRowTops[i] + rowBottom) / 2f)
            {
                slot = i + 1;
            }
        }

        return slot;
    }

    private void DrawDropLine(int slot, float card_left, float card_width)
    {
        var y = slot < this.SettingsRowTops.Count ? this.SettingsRowTops[slot] : this.SettingsListBottom;
        var color = Plugin.Glass.Look.Accent.ToAbgr();
        ImGui.GetForegroundDrawList().AddLine(new Vector2(card_left, y), new Vector2(card_left + card_width, y), color, DropLineThickness * ImGuiHelpers.GlobalScale);
    }

    private void DeleteGroup(Category group)
    {
        ServiceContext.CategoryService.DeleteCategory(group);
        if (this.WorkingGroupId == group.Id)
        {
            this.WorkingGroupId = -1;
        }

        this.NotifyConfigChanged();
    }

    private void AskToRemoveSettings(Category group)
    {
        var groupId = group.Id;
        this.GroupPrompt.Ask(
            string.Format(RemoveSettingsQuestion, group.Name),
            new PromptChoice(DeleteSettingsLabel, () =>
            {
                ServiceContext.CategoryService.RemoveCategorySettings(groupId);
                if (this.WorkingGroupId == groupId)
                {
                    this.WorkingGroupId = -1;
                }

                this.NotifyConfigChanged();
            }),
            new PromptChoice(CancelLabel, () => { }));
    }

    private void RenameGroup(int group_id, string name)
    {
        var group = ServiceContext.CategoryService.GetCategoryById(group_id);
        if (group == null)
        {
            return;
        }

        group.Name = name;
        ServiceContext.CategoryService.UpdateCategory(group);
        this.NotifyConfigChanged();
    }

    private void DrawNewCategoryInput()
    {
        var rightColumnX = ImGui.GetCursorScreenPos().X + ((ImGui.GetContentRegionAvail().X + ImGui.GetStyle().ItemSpacing.X) / 2f) + ImGui.GetStyle().WindowPadding.X;
        var name = this.NewGroupInput.Draw(rightColumnX);
        if (name == null)
        {
            return;
        }

        ServiceContext.CategoryService.CreateCategory(name);
        this.NotifyConfigChanged();
    }

    #endregion
}
