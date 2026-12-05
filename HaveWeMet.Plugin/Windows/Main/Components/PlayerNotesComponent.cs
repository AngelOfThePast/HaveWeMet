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
using HaveWeMet.Domain;
using HaveWeMet.Models;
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
    private const string GroupsHelp = "Groups are sets of players. Inherited groups come from defaults and list syncs and can't be removed here.";
    private const string PlayerGroupsLabel = "Player Groups";
    private const string PlayerGroupsHelp = "The groups you added this player to yourself.";
    private const string PlayerAddedHeading = "Added by you";
    private const string InheritedHeading = "Inherited";
    private static readonly PillAction RemoveGroupAction = new(FontAwesomeIcon.Trash, "Remove from this group");
    private static readonly PillAction MakePlayerAddedAction = new(FontAwesomeIcon.Plus, "Add to this group yourself");
    private const string TagsHelp = "Tags are colored labels for your own reference. They do not change how a player looks.";
    private const float HelpSpacing = 4f;

    private readonly IMainPresenter Presenter;
    private readonly PillTabs Tabs = new("PlayerNotesTabs");
    private int SelectedTagIndex;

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

    private static void DrawCategoriesTab(PlayerView player)
    {
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
            Helper.TextWrapped(GroupsHelp);

        DrawPlayerGroupsCombo(player);
        DrawGroupPillSection(PlayerAddedHeading, player, player.GroupPills.Where(pill => pill.IsPlayerAdded).ToList());
        DrawGroupPillSection(InheritedHeading, player, player.GroupPills.Where(pill => !pill.IsPlayerAdded).ToList());
    }

    private static void DrawPlayerGroupsCombo(PlayerView player)
    {
        var groupOptions = ServiceContext.CategoryService.GetCategories(false)
            .Select(category => new Helper.CheckOption(category.Id, category.Name))
            .ToList();
        var playerAddedIds = player.GroupPills.Where(pill => pill.IsPlayerAdded).Select(pill => pill.Category.Id).ToList();
        var previousIds = playerAddedIds.ToList();

        bool changed;
        using (ImRaii.Disabled(groupOptions.Count == 0))
            changed = Helper.CheckCombo(PlayerGroupsLabel, groupOptions, playerAddedIds, PlayerGroupsHelp);

        if (!changed)
            return;

        foreach (var addedId in playerAddedIds.Except(previousIds))
            AddPlayerGroup(player, addedId);

        foreach (var removedId in previousIds.Except(playerAddedIds))
            RemovePlayerGroup(player, removedId);
    }

    private static void AddPlayerGroup(PlayerView player, int categoryId)
    {
        var category = ServiceContext.CategoryService.GetCategoryById(categoryId);
        if (category == null)
            return;

        PlayerCategoryService.AssignCategoryToPlayer(player.Id, categoryId, GroupSource.Manual);
        player.MarkGroupPlayerAdded(category);
    }

    private static void RemovePlayerGroup(PlayerView player, int categoryId)
    {
        PlayerCategoryService.RemoveSourceFromPlayer(player.Id, categoryId, GroupSource.Manual);
        player.UnmarkGroupPlayerAdded(categoryId);
    }

    private static void DrawGroupPillSection(string heading, PlayerView player, IReadOnlyList<GroupPillView> pills)
    {
        if (pills.Count == 0)
            return;

        ImGuiHelpers.ScaledDummy(HelpSpacing);
        ImGui.TextDisabled(heading);
        for (var i = 0; i < pills.Count; i++)
        {
            if (i > 0)
                PlaceNextPill(pills[i]);

            DrawGroupPill(player, pills[i]);
        }
    }

    private static void PlaceNextPill(GroupPillView pill)
    {
        ImGui.SameLine();
        if (ImGui.GetContentRegionAvail().X < PillWidth(pill))
            ImGui.NewLine();
    }

    private static float PillWidth(GroupPillView pill) => Pill.Width(pill.Category.Name, PillActionFor(pill).HasValue);

    private static PillAction? PillActionFor(GroupPillView pill)
    {
        if (pill.IsPlayerAdded)
            return RemoveGroupAction;

        return pill.CanBecomePlayerAdded ? MakePlayerAddedAction : null;
    }

    private static void DrawGroupPill(PlayerView player, GroupPillView pill)
    {
        var background = Sheets.GetUiColorAsVector4(PlayerConfigService.GetCategoryColor(pill.Category));
        var style = new PillStyle(background, Sheets.GetLegibleFontColor(background));
        var actionClicked = Pill.Draw($"##GroupPill{pill.Category.Id}", pill.Category.Name, style, PillActionFor(pill), pill.InheritedSourceText);
        if (!actionClicked)
            return;

        if (pill.IsPlayerAdded)
            RemovePlayerGroup(player, pill.Category.Id);
        else
            AddPlayerGroup(player, pill.Category.Id);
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
