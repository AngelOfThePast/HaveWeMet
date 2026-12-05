using System;
using System.Linq;
using System.Numerics;
using Dalamud.Interface;
using Dalamud.Interface.Colors;
using Dalamud.Interface.Utility;
using Dalamud.Interface.Utility.Raii;
using Dalamud.Bindings.ImGui;
using Glasswork.Backend;
using HaveWeMet.Domain;
using HaveWeMet.Resource;
using HaveWeMet.Windows.Components;
using HaveWeMet.Windows.Main.Presenters;
using HaveWeMet.Windows.ViewModels;

namespace HaveWeMet.Windows.Main.Components;

public class PlayerNotesComponent : ViewComponent
{
    private const string NotesTabLabel = "Notes";
    private const string NotesHint = "Personal notes about this player";
    private const int NotesMaxLength = 2000;
    private const int MinNotesLines = 4;
    private const int NotesBottomMarginLines = 1;
    private const string GroupsTabLabel = "Groups";
    private const string TagsTabLabel = "Tags";
    private const string CategoriesHelp = "Groups organize players in your list. They can override colors, icons, nameplates and alerts.";
    private const string TagsHelp = "Tags are colored labels for your own reference. They do not change how a player looks.";
    private const float HelpSpacing = 4f;

    private readonly IMainPresenter Presenter;
    private readonly PillTabs Tabs = new("PlayerNotesTabs");
    private int SelectedTagIndex;
    private int SelectedCategoryIndex;

    public PlayerNotesComponent(IMainPresenter presenter)
    {
        Presenter = presenter;
    }

    public override void Draw()
    {
        var player = Presenter.GetSelectedPlayer();
        if (player == null)
            return;

        using var child = ImRaii.Child("###PlayerSummaryNotes", new Vector2(-1, 0), false);
        if (!child.Success)
            return;

        Tabs.Draw(
        [
            new PillTab(NotesTabLabel, () => DrawNotes(player)),
            new PillTab(GroupsTabLabel, () => DrawCategoriesTab(player)),
            new PillTab(TagsTabLabel, () => DrawTagsTab(player)),
        ]);
    }

    private void DrawNotes(PlayerView player)
    {
        var notes = player.Notes;
        var lines = Math.Max((int)(ImGui.GetContentRegionAvail().Y / ImGui.GetTextLineHeightWithSpacing()) - NotesBottomMarginLines, MinNotesLines);
        ImGui.PushID("PlayerNotesText");
        var changed = Gw.TextArea(ref notes, NotesHint, NotesMaxLength, lines);
        ImGui.PopID();
        if (changed)
        {
            player.Notes = notes;
            ServiceContext.PlayerDataService.UpdatePlayerNotes(player.Id, notes);
        }
    }

    private void DrawCategoriesTab(PlayerView player)
    {
        ImGui.TextDisabled(CategoriesHelp);
        ImGuiHelpers.ScaledDummy(HelpSpacing);
        DrawCategoryCombo(player);
        ImGuiHelpers.ScaledDummy(HelpSpacing);
        DrawAssignedCategories(player);
    }

    private void DrawTagsTab(PlayerView player)
    {
        ImGui.TextDisabled(TagsHelp);
        ImGuiHelpers.ScaledDummy(HelpSpacing);
        DrawTagCombo(player);
        ImGuiHelpers.ScaledDummy(HelpSpacing);
        DrawAssignedTags(player);
    }

    private static float AssignedChildHeight(int itemCount)
    {
        if (itemCount == 0)
            return ImGuiHelpers.GlobalScale;

        return (int)Math.Ceiling((double)itemCount / 3) * ImGui.GetTextLineHeightWithSpacing();
    }

    private void DrawCategoryCombo(PlayerView player)
    {
        var categoryNames = player.UnassignedCategories.Select(category => category.Name).Prepend(string.Empty).ToList();
        using var disabled = ImRaii.Disabled(categoryNames.Count == 1);

        if (Helper.Combo("###AddPlayerCategory", ref SelectedCategoryIndex, categoryNames, 160, false))
        {
            if (SelectedCategoryIndex != 0)
            {
                var selectedCategory = ServiceContext.CategoryService.GetCategoryByName(categoryNames[SelectedCategoryIndex]);
                if (selectedCategory != null && player.AssignedCategories.All(category => category.Id != selectedCategory.Id))
                {
                    PlayerCategoryService.AssignCategoryToPlayer(player.Id, selectedCategory.Id);
                    player.AssignedCategories.Add(selectedCategory);
                    player.UnassignedCategories.RemoveAt(SelectedCategoryIndex - 1);
                    SelectedCategoryIndex = 0;
                }
            }
        }
    }

    private void DrawTagCombo(PlayerView player)
    {
        var tagNames = player.UnassignedTags.Select(tag => tag.Name).Prepend(string.Empty).ToList();
        using var disabled = ImRaii.Disabled(tagNames.Count == 1);

        if (Helper.Combo("###AddPlayerTag", ref SelectedTagIndex, tagNames, 160, false))
        {
            if (SelectedTagIndex != 0)
            {
                var selectedTag = ServiceContext.TagService.GetTagByName(tagNames[SelectedTagIndex]);
                if (selectedTag != null && player.AssignedTags.All(tag => tag.Id != selectedTag.Id))
                {
                    PlayerTagService.AssignTag(player.Id, selectedTag.Id);
                    player.AssignedTags.Add(selectedTag);
                    player.UnassignedTags.RemoveAt(SelectedTagIndex - 1);
                    SelectedTagIndex = 0;
                }
            }
        }
    }

    private void DrawAssignedCategories(PlayerView player)
    {
        using var child = ImRaii.Child("AssignedCategories", new Vector2(0, AssignedChildHeight(player.AssignedCategories.Count)), false);
        if (!child.Success)
            return;

        for (var i = 0; i < player.AssignedCategories.Count; i++)
        {
            var category = player.AssignedCategories[i];
            var colorUint = PlayerConfigService.GetCategoryColor(category);
            var color = Sheets.GetUiColorAsVector4(colorUint);
            var fontColor = Sheets.GetLegibleFontColor(color);

            using (ImRaii.PushColor(ImGuiCol.Text, fontColor).Push(ImGuiCol.Button, color)
                         .Push(ImGuiCol.ButtonActive, color).Push(ImGuiCol.ButtonHovered, color))
            {
                if (category.IsDynamicCategory())
                {
                    ImGui.SmallButton(category.Name);
                }
                else
                {
                    if (ImGui.SmallButton($"{category.Name} x"))
                    {
                        PlayerCategoryService.UnassignCategoryFromPlayer(player.Id, category.Id);
                        player.AssignedCategories.RemoveAll(assignedCategory => assignedCategory.Id == category.Id);
                        player.UnassignedCategories.Add(category);
                    }
                }
            }

            if (ImGui.IsItemHovered())
                ImGui.SetTooltip(category.IsDynamicCategory() ? Language.UnassignDynamicCategoryTooltip : Language.UnassignCategoryTooltip);

            if ((i + 1) % 3 != 0 && i != player.AssignedCategories.Count - 1)
                ImGui.SameLine();
        }
    }

    private void DrawAssignedTags(PlayerView player)
    {
        using var child = ImRaii.Child("AssignedTags", new Vector2(0, AssignedChildHeight(player.AssignedTags.Count)), false);
        if (!child.Success)
            return;

        for (var i = 0; i < player.AssignedTags.Count; i++)
        {
            var tag = player.AssignedTags[i];
            var color = Sheets.GetUiColorAsVector4(tag.Color);
            var fontColor = Sheets.GetLegibleFontColor(color);

            using (ImRaii.PushColor(ImGuiCol.Text, fontColor).Push(ImGuiCol.Button, color)
                         .Push(ImGuiCol.ButtonActive, color).Push(ImGuiCol.ButtonHovered, color))
            {
                if (ImGui.SmallButton($"{tag.Name} x"))
                {
                    PlayerTagService.UnassignTagFromPlayer(player.Id, tag.Id);
                    player.AssignedTags.RemoveAll(assignedTag => assignedTag.Id == tag.Id);
                    player.UnassignedTags.Add(tag);
                }
            }

            if ((i + 1) % 3 != 0 && i != player.AssignedTags.Count - 1)
                ImGui.SameLine();
        }
    }
}
