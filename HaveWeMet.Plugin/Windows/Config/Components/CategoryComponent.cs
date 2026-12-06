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
    private const float RowGrowPixels = 3f;
    private const float RowHoverSpeed = 14f;
    private const float RowHoverAlpha = 0.18f;
    private const float RowBorderAlpha = 0.6f;
    private const float RowRounding = 8f;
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
    private const float RenamePopupWidth = 320f;
    private const float DropLineThickness = 2f;
    private const float NewGroupFieldWidth = 240f;
    private const string AddGroupTooltip = "Add group";
    private const string GroupClickHint = "Click on a group to rename or delete it.";

    private readonly PillTabs Tabs = new("CategoryTabs");
    private readonly PillTabs OverrideTabs = new("CategoryOverrideTabs");
    private readonly ConfirmPrompt GroupPrompt = new("##GroupManagePrompt");

    private string CategoryInput = string.Empty;
    private PlayerConfig? WorkingGroupConfig;
    private int WorkingGroupId = -1;
    private bool HasUnsavedGroupChanges;
    private int SelectedCategoryIndex;

    private int RenamingGroupId;
    private string RenameText = string.Empty;
    private bool RenameOpenRequested;

    private int DraggingGroupId;
    private readonly List<float> SettingsRowTops = [];
    private float SettingsListBottom;

    private int MenuGroupId;
    private bool MenuOpenRequested;
    private float SmallButtonWidth;
    private readonly Dictionary<int, float> RowHover = [];

    public override void Draw()
    {
        var settingsGroups = ServiceContext.CategoryService.GetSettingsCategories();
        var tabs = new List<PillTab> { new(ManageTabLabel, DrawCategoryManagementTab) };
        if (settingsGroups.Count > 0)
            tabs.Add(new PillTab(Language.Settings, () => DrawEditCategoriesTab(settingsGroups)));

        Tabs.Draw(tabs);
    }

    private void DrawEditCategoriesTab(IReadOnlyList<Category> categories)
    {
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
            Helper.TextWrapped(SettingsExplanation);

        ImGuiHelpers.ScaledDummy(2f);
        var categoryNames = categories.Select(category => category.Name).ToList();
        Helper.Combo(Language.SelectCategory, ref SelectedCategoryIndex, categoryNames, 250);
        if (SelectedCategoryIndex >= 0 && SelectedCategoryIndex < categories.Count)
            DrawTabBar(categories[SelectedCategoryIndex]);
    }

    private void DrawTabBar(Category category)
    {
        ImGuiHelpers.ScaledDummy(3f);
        ImGuiHelpers.ScaledIndent(6f);
        if (WorkingGroupId != category.Id)
        {
            WorkingGroupId = category.Id;
            WorkingGroupConfig = null;
            HasUnsavedGroupChanges = false;
        }

        if (WorkingGroupConfig == null || !HasUnsavedGroupChanges)
            WorkingGroupConfig = category.PlayerConfig.Clone();

        WorkingGroupConfig.PlayerConfigType = PlayerConfigType.Category;
        var drawnConfig = PlayerConfigComponent.DrawCategoryConfigTabs(OverrideTabs, WorkingGroupConfig, () => DrawSaveGroupButton(category));
        if (!drawnConfig.IsChanged)
            return;

        drawnConfig.IsChanged = false;
        HasUnsavedGroupChanges = true;
    }

    private void DrawSaveGroupButton(Category category)
    {
        if (Helper.FooterButton(SaveLabel, SaveTooltip, HasUnsavedGroupChanges))
            SaveGroupSettings(category);
    }

    private void SaveGroupSettings(Category category)
    {
        if (WorkingGroupConfig == null)
            return;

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
        ImGuiHelpers.ScaledDummy(2f);

        var columnWidth = (ImGui.GetContentRegionAvail().X - ImGui.GetStyle().ItemSpacing.X) / 2f;
        var captionHeight = CaptionHeight(columnWidth);
        DrawColumn("PlainGroupsColumn", columnWidth, () => DrawPlainGroups(captionHeight));
        ImGui.SameLine();
        DrawColumn("SettingsGroupsColumn", columnWidth, () => DrawSettingsGroups(captionHeight));

        DrawGroupMenu();
        GroupPrompt.Draw();
        DrawRenamePopup();
    }

    private static void DrawColumn(string id, float width, Action drawContent)
    {
        using var child = ImRaii.Child(id, new Vector2(width, 0f), false, ImGuiWindowFlags.AlwaysUseWindowPadding | ImGuiWindowFlags.NoBackground);
        if (child.Success)
            drawContent();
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
        ImGui.TextUnformatted(heading);
        var captionTop = ImGui.GetCursorPosY();
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
            Helper.TextWrapped(caption);

        ImGui.SetCursorPosY(captionTop + captionHeight + ImGui.GetStyle().ItemSpacing.Y);
    }

    private void DrawPlainGroups(float captionHeight)
    {
        DrawListHeading(PlainGroupsHeading, PlainGroupsCaption, captionHeight);
        var groups = ServiceContext.CategoryService.GetPlainCategories();
        Gw.BeginCard(0f, null);
        if (groups.Count == 0)
            ImGui.TextDisabled(EmptyListText);

        foreach (var group in groups)
        {
            using var id = ImRaii.PushId(group.Id);
            var rowMin = ImGui.GetCursorScreenPos();
            var rowWidth = ImGui.GetContentRegionAvail().X;
            Gw.BeginRow(group.Name, default, $"PlainGroup{group.Id}");
            ImGui.BeginGroup();
            if (Gw.IconButton(FontAwesomeIcon.ArrowRight.ToIconString(), ButtonStyle.Default, ButtonSize.Small, MoveInTooltip))
                MoveToSettings(group);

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
            ImGui.TextDisabled(EmptyListText);

        var leadingPad = LeadingButtonPad();
        for (var position = 0; position < groups.Count; position++)
        {
            var group = groups[position];
            using var id = ImRaii.PushId(group.Id);
            var rowMin = ImGui.GetCursorScreenPos();
            var rowWidth = ImGui.GetContentRegionAvail().X;
            SettingsRowTops.Add(rowMin.Y);
            Gw.BeginRow($"{leadingPad}{position + 1}. {group.Name}", default, $"SettingsGroup{group.Id}");
            ImGui.BeginGroup();
            DrawDragGrip(group);
            ImGui.EndGroup();
            var gripTop = ImGui.GetItemRectMin().Y;
            var buttonsHovered = ImGui.IsItemHovered();
            Gw.EndRow();
            buttonsHovered |= DrawMoveOutButton(group, rowMin, gripTop);
            HandleRowInteraction(group, rowMin, rowWidth, buttonsHovered);
        }

        SettingsListBottom = ImGui.GetCursorScreenPos().Y;
        var cardLeft = ImGui.GetCursorScreenPos().X;
        var cardWidth = ImGui.GetContentRegionAvail().X;
        Gw.EndCard();

        HandleDrag(groups, cardLeft, cardWidth);
    }

    private string LeadingButtonPad()
    {
        var buttonWidth = SmallButtonWidth > 0f ? SmallButtonWidth : ImGui.GetFrameHeight();
        var spaceWidth = Math.Max(1f, ImGui.CalcTextSize(" ").X);
        var count = (int)Math.Ceiling((buttonWidth + ImGui.GetStyle().ItemSpacing.X) / spaceWidth);
        return new string(' ', count);
    }

    private bool DrawMoveOutButton(Category group, Vector2 rowMin, float gripTop)
    {
        var resume = ImGui.GetCursorScreenPos();
        ImGui.SetCursorScreenPos(new Vector2(rowMin.X, gripTop));
        if (Gw.IconButton(FontAwesomeIcon.ArrowLeft.ToIconString(), ButtonStyle.Default, ButtonSize.Small, MoveOutTooltip))
            AskToRemoveSettings(group);

        var hovered = ImGui.IsItemHovered();
        SmallButtonWidth = ImGui.GetItemRectSize().X;
        ImGui.SetCursorScreenPos(resume);
        return hovered;
    }

    private void HandleRowInteraction(Category group, Vector2 rowMin, float rowWidth, bool buttonsHovered)
    {
        var rowMax = new Vector2(rowMin.X + rowWidth, ImGui.GetCursorScreenPos().Y - ImGui.GetStyle().ItemSpacing.Y);
        var rowHovered = DraggingGroupId == 0 && !buttonsHovered && ImGui.IsWindowHovered() && ImGui.IsMouseHoveringRect(rowMin, rowMax);
        var hover = AnimateRowHover(group.Id, rowHovered);
        if (hover > 0f)
            DrawRowHighlight(rowMin, rowMax, hover);

        if (!rowHovered)
            return;

        ImGui.SetMouseCursor(ImGuiMouseCursor.Hand);
        if (!ImGui.IsMouseClicked(ImGuiMouseButton.Left) && !ImGui.IsMouseClicked(ImGuiMouseButton.Right))
            return;

        MenuGroupId = group.Id;
        MenuOpenRequested = true;
    }

    private float AnimateRowHover(int groupId, bool hovered)
    {
        var current = RowHover.GetValueOrDefault(groupId);
        var target = hovered ? 1f : 0f;
        var step = ImGui.GetIO().DeltaTime * RowHoverSpeed;
        current = current < target ? Math.Min(target, current + step) : Math.Max(target, current - step);
        RowHover[groupId] = current;
        return current;
    }

    private static void DrawRowHighlight(Vector2 rowMin, Vector2 rowMax, float amount)
    {
        var grow = RowGrowPixels * ImGuiHelpers.GlobalScale * amount;
        var min = rowMin - new Vector2(grow, grow);
        var max = rowMax + new Vector2(grow, grow);
        var accent = Plugin.Glass.Look.Accent;
        var rounding = RowRounding * ImGuiHelpers.GlobalScale;
        var drawList = ImGui.GetWindowDrawList();
        drawList.AddRectFilled(min, max, accent.WithAlpha(RowHoverAlpha * amount).ToAbgr(), rounding);
        drawList.AddRect(min, max, accent.WithAlpha(RowBorderAlpha * amount).ToAbgr(), rounding);
    }

    private void DrawGroupMenu()
    {
        if (MenuOpenRequested)
        {
            ImGui.OpenPopup(GroupMenuPopupId);
            MenuOpenRequested = false;
        }

        ImGui.SetNextWindowSize(new Vector2(GroupMenuWidth * ImGuiHelpers.GlobalScale, 0f));
        using var clearBackground = ImRaii.PushColor(ImGuiCol.PopupBg, Vector4.Zero).Push(ImGuiCol.Border, Vector4.Zero);
        using var noPadding = ImRaii.PushStyle(ImGuiStyleVar.WindowPadding, Vector2.Zero);
        using var popup = ImRaii.Popup(GroupMenuPopupId);
        if (!popup.Success)
            return;

        var group = ServiceContext.CategoryService.GetCategoryById(MenuGroupId);
        if (group == null)
        {
            ImGui.CloseCurrentPopup();
            return;
        }

        if (Gw.BeginCard(0f, null))
            DrawGroupMenuItems(group);

        Gw.EndCard();
    }

    private void DrawGroupMenuItems(Category group)
    {
        if (MenuItem(RenameLabel, FontAwesomeIcon.Pen))
        {
            RenamingGroupId = group.Id;
            RenameText = group.Name;
            RenameOpenRequested = true;
        }

        if (group.HasSettings)
        {
            if (MenuItem(RemoveSettingsLabel, FontAwesomeIcon.ArrowLeft))
                AskToRemoveSettings(group);
        }
        else if (MenuItem(AddSettingsLabel, FontAwesomeIcon.ArrowRight))
        {
            MoveToSettings(group);
        }

        if (group.IsDynamicCategory())
        {
            if (MenuItem(ResetNameLabel, FontAwesomeIcon.Redo))
            {
                SocialListService.ResetCategoryName(group);
                NotifyConfigChanged();
            }
        }
        else if (MenuItem(DeleteLabel, FontAwesomeIcon.Trash))
        {
            DeleteGroup(group);
        }
    }

    private static bool MenuItem(string label, FontAwesomeIcon icon)
    {
        if (!Gw.Row(label, default, default, icon.ToIconString(), null, false, default))
            return false;

        ImGui.CloseCurrentPopup();
        return true;
    }

    private void MoveToSettings(Category group)
    {
        ServiceContext.CategoryService.MoveCategoryToSettings(group.Id);
        NotifyConfigChanged();
    }

    private void DrawDragGrip(Category group)
    {
        Gw.IconButton(FontAwesomeIcon.GripLines.ToIconString(), ButtonStyle.Plain, ButtonSize.Small, DragTooltip);
        if (ImGui.IsItemActive() && ImGui.IsMouseDragging(ImGuiMouseButton.Left))
            DraggingGroupId = group.Id;
    }

    private void HandleDrag(IReadOnlyList<Category> groups, float cardLeft, float cardWidth)
    {
        if (DraggingGroupId == 0)
            return;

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
            return;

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
                slot = i + 1;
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
            WorkingGroupId = -1;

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
                    WorkingGroupId = -1;
                NotifyConfigChanged();
            }),
            new PromptChoice(CancelLabel, () => { }));
    }

    private void DrawRenamePopup()
    {
        if (RenameOpenRequested)
        {
            ImGui.OpenPopup(RenamePopupId);
            RenameOpenRequested = false;
        }

        var viewport = ImGui.GetMainViewport();
        ImGui.SetNextWindowPos(viewport.Pos + (viewport.Size * 0.5f), ImGuiCond.Appearing, new Vector2(0.5f, 0.5f));
        ImGui.SetNextWindowSize(new Vector2(RenamePopupWidth * ImGuiHelpers.GlobalScale, 0f));
        using var popup = ImRaii.PopupModal(RenamePopupId, ImGuiWindowFlags.NoTitleBar | ImGuiWindowFlags.NoResize);
        if (!popup.Success)
            return;

        Gw.TextWrapped(RenameHeading, TextRole.Headline, null);
        if (ImGui.IsWindowAppearing())
            ImGui.SetKeyboardFocusHere();

        ImGui.SetNextItemWidth(ImGui.GetContentRegionAvail().X);
        ImGui.PushID("RenameGroupText");
        Gw.TextField(ref RenameText, RenameHeading, default, MaxNameLength);
        ImGui.PopID();
        var submitted = EnterPressedOnLastItem();
        ImGui.Separator();

        var save = Helper.GlassButton(SaveLabel) || submitted;
        ImGui.SameLine();
        var cancel = Helper.GlassButton(CancelLabel);

        if (save)
            SaveRename();

        if (save || cancel)
            ImGui.CloseCurrentPopup();
    }

    private static bool EnterPressedOnLastItem() =>
        ImGui.IsItemDeactivated() && (ImGui.IsKeyPressed(ImGuiKey.Enter) || ImGui.IsKeyPressed(ImGuiKey.KeypadEnter));

    private void SaveRename()
    {
        var name = RenameText.Trim();
        var group = ServiceContext.CategoryService.GetCategoryById(RenamingGroupId);
        if (group == null || name.Length == 0)
            return;

        group.Name = name;
        ServiceContext.CategoryService.UpdateCategory(group);
        NotifyConfigChanged();
    }

    private static void DrawGroupClickHint(float hintX, float fieldTop, float fieldHeight)
    {
        var hintY = fieldTop + ((fieldHeight - ImGui.GetTextLineHeight()) / 2f);
        ImGui.GetWindowDrawList().AddText(new Vector2(hintX, hintY), ImGui.GetColorU32(ImGuiCol.TextDisabled), GroupClickHint);
    }

    private void DrawNewCategoryInput()
    {
        var rightColumnX = ImGui.GetCursorScreenPos().X + ((ImGui.GetContentRegionAvail().X + ImGui.GetStyle().ItemSpacing.X) / 2f) + ImGui.GetStyle().WindowPadding.X;
        ImGui.SetNextItemWidth(NewGroupFieldWidth * ImGuiHelpers.GlobalScale);
        ImGui.PushID("AddCategoryInput");
        Gw.TextField(ref CategoryInput, Language.NewCategoryHint, default, MaxNameLength);
        ImGui.PopID();
        var submitted = EnterPressedOnLastItem();
        var fieldTop = ImGui.GetItemRectMin().Y;
        var fieldHeight = ImGui.GetItemRectSize().Y;
        ImGui.SameLine();
        var clicked = Gw.IconButton(FontAwesomeIcon.Plus.ToIconString(), ButtonStyle.Prominent, ButtonSize.Regular, AddGroupTooltip);
        DrawGroupClickHint(rightColumnX, fieldTop, fieldHeight);
        if ((!submitted && !clicked) || string.IsNullOrWhiteSpace(CategoryInput))
            return;

        ServiceContext.CategoryService.CreateCategory(CategoryInput.Trim());
        CategoryInput = string.Empty;
        NotifyConfigChanged();
    }
}
