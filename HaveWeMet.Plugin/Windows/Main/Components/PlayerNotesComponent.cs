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
    private const string PlayerTagsLabel = "Player Tags";
    private const string PlayerTagsHelp = "The tags this player has.";
    private static readonly PillAction RemoveTagAction = new(FontAwesomeIcon.Trash, "Remove this tag");
    private const float HelpSpacing = 4f;

    private readonly IMainPresenter Presenter;
    private readonly PillTabs Tabs = new("PlayerNotesTabs");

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
                PlaceNextPill(PillWidth(pills[i]));

            DrawGroupPill(player, pills[i]);
        }
    }

    private static void PlaceNextPill(float pillWidth)
    {
        ImGui.SameLine();
        if (ImGui.GetContentRegionAvail().X < pillWidth)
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
        var style = PillStyle.FromUiColor(PlayerConfigService.GetCategoryColor(pill.Category));
        var actionClicked = Pill.Draw($"##GroupPill{pill.Category.Id}", pill.Category.Name, style, PillActionFor(pill), pill.InheritedSourceText);
        if (!actionClicked)
            return;

        if (pill.IsPlayerAdded)
            RemovePlayerGroup(player, pill.Category.Id);
        else
            AddPlayerGroup(player, pill.Category.Id);
    }

    private static void DrawTagsTab(PlayerView player)
    {
        using (ImRaii.PushColor(ImGuiCol.Text, ImGui.GetColorU32(ImGuiCol.TextDisabled)))
            Helper.TextWrapped(TagsHelp);

        DrawPlayerTagsCombo(player);
        var tags = VisibleTags(player);
        if (tags.Count == 0)
            return;

        ImGuiHelpers.ScaledDummy(HelpSpacing);
        for (var i = 0; i < tags.Count; i++)
        {
            var action = tags[i].IsDefault ? (PillAction?)null : RemoveTagAction;
            if (i > 0)
                PlaceNextPill(TagPill.Width(tags[i], action.HasValue));

            if (TagPill.Draw($"##TagPill{tags[i].Id}", tags[i], action))
                RemovePlayerTag(player, tags[i].Id);
        }
    }

    private static List<Tag> VisibleTags(PlayerView player) =>
        player.AssignedTags
            .Select(tag => ServiceContext.TagService.GetTagById(tag.Id) ?? tag)
            .Where(tag => !tag.IsHidden)
            .OrderBy(tag => tag.Type)
            .ThenBy(tag => tag.Name, StringComparer.OrdinalIgnoreCase)
            .ToList();

    private static void DrawPlayerTagsCombo(PlayerView player)
    {
        var tagOptions = ServiceContext.TagService.GetAllTags()
            .Where(tag => !tag.IsDefault)
            .OrderBy(tag => tag.Name, StringComparer.OrdinalIgnoreCase)
            .Select(tag => new Helper.CheckOption(tag.Id, tag.Name))
            .ToList();
        var assignedIds = player.AssignedTags.Where(tag => !tag.IsDefault).Select(tag => tag.Id).ToList();
        var previousIds = assignedIds.ToList();

        bool changed;
        using (ImRaii.Disabled(tagOptions.Count == 0))
            changed = Helper.CheckCombo(PlayerTagsLabel, tagOptions, assignedIds, PlayerTagsHelp);

        if (!changed)
            return;

        foreach (var addedId in assignedIds.Except(previousIds))
            AddPlayerTag(player, addedId);

        foreach (var removedId in previousIds.Except(assignedIds))
            RemovePlayerTag(player, removedId);
    }

    private static void AddPlayerTag(PlayerView player, int tagId)
    {
        var tag = ServiceContext.TagService.GetTagById(tagId);
        if (tag == null || player.AssignedTags.Any(assigned => assigned.Id == tagId))
            return;

        PlayerTagService.AssignTag(player.Id, tagId);
        player.AssignedTags.Add(tag);
        player.UnassignedTags.RemoveAll(unassigned => unassigned.Id == tagId);
    }

    private static void RemovePlayerTag(PlayerView player, int tagId)
    {
        var tag = player.AssignedTags.FirstOrDefault(assigned => assigned.Id == tagId);
        if (tag == null)
            return;

        PlayerTagService.UnassignTagFromPlayer(player.Id, tagId);
        player.AssignedTags.Remove(tag);
        player.UnassignedTags.Add(tag);
    }
}
